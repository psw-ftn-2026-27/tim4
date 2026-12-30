using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourBrowsing;

public sealed class TourBrowsingQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly PathPlanning _pathPlanning;
    private readonly IPaymentApi _paymentApi;

    public TourBrowsingQueries(ITourReadRepository tourReadRepository, ITourRepository tourRepository,
        ITourExecutionReadRepository executionReadRepository, PathPlanning pathPlanning, IPaymentApi paymentApi)
    {
        _tourReadRepository = tourReadRepository;
        _tourRepository = tourRepository;
        _executionReadRepository = executionReadRepository;
        _pathPlanning = pathPlanning;
        _paymentApi = paymentApi;
    }

    public async Task<PageResult<PublishedTourDto>> GetPublishedAsync(PublishedTourSearchDto search, Guid viewerId,
        int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        // Built before any tour is read, so an invalid departure is rejected even when no tour matches.
        var departure = DepartureOf(search);

        // Prices and discounts live in Payment, and key points are stored as JSON, so the database cannot
        // filter or sort by price or discount or filter by the circle. The rating of the story is derived
        // by the tour itself. Without such a criterion the database pages the tours and only the shown
        // tours get their prices and pins.
        if (departure is null && !UsesCircle(search) && !UsesPriceOrDiscount(search))
        {
            var tourPage = await _tourReadRepository.GetPublishedAsync(search, page, pageSize);
            var pageLocations = await _tourReadRepository.GetVisibleKeyPointLocationsAsync(tourPage.Items.Select(tour => tour.Id).ToList());
            var pageItems = await WithPricesAndPinsAsync(tourPage.Items, pageLocations, viewerId);
            return new PageResult<PublishedTourDto>(pageItems, tourPage.TotalCount);
        }

        var matching = await FindAllMatchingAsync(search, departure, viewerId);
        var items = matching
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return new PageResult<PublishedTourDto>(items, matching.Count);
    }

    private static Departure? DepartureOf(PublishedTourSearchDto search)
    {
        if (search.Departure is null)
        {
            return null;
        }
        // The server can run in another time zone, so now is moved to the tourist's offset.
        var now = DateTimeOffset.UtcNow.ToOffset(search.Departure.Value.Offset).DateTime;
        return new Departure(search.Departure.Value.DateTime, search.Transport, now);
    }

    private static bool UsesCircle(PublishedTourSearchDto search) =>
        search.Latitude is not null && search.Longitude is not null && search.RadiusInKm is not null;

    private static bool UsesPriceOrDiscount(PublishedTourSearchDto search) =>
        search.PriceFrom is not null || search.PriceTo is not null || search.OnlyDiscounted
        || search.Sort is TourSort.PriceAscending or TourSort.PriceDescending or TourSort.HighestDiscount;

    // Loads every tour meeting the criteria the database knows, and applies here the circle, the
    // discount filter, the price range, the departure, and the sort by price, discount, or rating.
    private async Task<List<PublishedTourDto>> FindAllMatchingAsync(PublishedTourSearchDto search,
        Departure? departure, Guid viewerId)
    {
        var allTours = await _tourReadRepository.GetAllPublishedAsync(search);
        var locations = await _tourReadRepository.GetVisibleKeyPointLocationsAsync(allTours.Select(tour => tour.Id).ToList());
        var toursInCircle = UsesCircle(search)
            ? WithinCircle(allTours, locations, new Location(search.Latitude!.Value, search.Longitude!.Value), search.RadiusInKm!.Value)
            : allTours;
        var tours = await WithPricesAndPinsAsync(toursInCircle, locations, viewerId);
        var offered = search.OnlyDiscounted
            ? tours.Where(tour => tour.DiscountPercent is not null).ToList()
            : tours;
        var matching = WithinPriceRange(offered, search.PriceFrom, search.PriceTo);
        // Last of the filters, because it plans every tour it gets.
        if (departure is not null)
        {
            matching = await WithStoryRatingsAsync(matching, departure, viewerId);
        }
        return SortByPriceDiscountOrRating(matching, search.Sort);
    }

    // The story is rated exactly as in the plan of the tour, so the aggregates are loaded; nothing is saved.
    // Tours that cannot be toured at that departure are left out.
    private async Task<List<PublishedTourDto>> WithStoryRatingsAsync(List<PublishedTourDto> tours,
        Departure departure, Guid viewerId)
    {
        var aggregates = await _tourRepository.GetByIdsAsync(tours.Select(tour => tour.Tour.Id).ToList());
        var plans = aggregates.ToDictionary(tour => tour.Id, tour => _pathPlanning.PlanFor(tour, departure, []));
        return tours
            .Where(tour => plans[tour.Tour.Id].CanBeToured)
            .Select(tour => tour with
            {
                StoryRating = plans[tour.Tour.Id].Rating,
                MissingKeyPoints = MissingKeyPointsDto.Of(plans[tour.Tour.Id], tour.IsPurchased || tour.Tour.AuthorId == viewerId)
            })
            .ToList();
    }

    // The pin is the first key point open without purchase, so the map never reveals a location
    // the visitor has yet to buy.
    private async Task<List<PublishedTourDto>> WithPricesAndPinsAsync(List<TourDto> tours,
        Dictionary<Guid, List<LocationDto>> locations, Guid viewerId)
    {
        // One call for all the tours, not one per tour.
        var inProgressTourId = await _executionReadRepository.GetInProgressTourIdAsync(viewerId);
        var purchasedIds = (await _paymentApi.GetPurchasedEntityIdsAsync(viewerId)).ToHashSet();
        var prices = await _paymentApi.GetPricesWithDiscountsByEntityIdsAsync(tours.Select(tour => tour.Id).ToList());
        return tours
            .Select(tour =>
            {
                var price = PriceForViewer(prices[tour.Id], tour.AuthorId, viewerId);
                return new PublishedTourDto(tour, price?.Price, price?.RegularPrice, price?.DiscountPercent,
                    locations[tour.Id].FirstOrDefault(), tour.Id == inProgressTourId, purchasedIds.Contains(tour.Id), StoryRating: null,
                    MissingKeyPoints: null);
            })
            .ToList();
    }

    // The author sees their own tour as if it had no discount. The discount is cancelled only here, before
    // any filter or sort, so they all treat the tour the same way.
    private static PriceWithDiscount? PriceForViewer(PriceWithDiscount? price, Guid authorId, Guid viewerId)
    {
        if (price is null || authorId != viewerId)
        {
            return price;
        }
        return new PriceWithDiscount(price.RegularPrice, price.RegularPrice, null);
    }

    // A tour is in the circle when at least one of its key points open without purchase is in it;
    // a tour without such key points never is.
    private static List<TourDto> WithinCircle(List<TourDto> tours, Dictionary<Guid, List<LocationDto>> locations,
        Location center, double radiusInKm)
    {
        return tours
            .Where(tour => locations[tour.Id]
                .Any(location => center.DistanceInKm(new Location(location.Latitude, location.Longitude)) <= radiusInKm))
            .ToList();
    }

    private static List<PublishedTourDto> WithinPriceRange(List<PublishedTourDto> tours, long? from, long? to)
    {
        if (from is null && to is null)
        {
            return tours;
        }
        // Bounds entered in the wrong order are swapped, so 50 to 20 means 20 to 50.
        if (from > to)
        {
            (from, to) = (to, from);
        }
        // A tour without a price never falls within a range.
        return tours
            .Where(tour => tour.Price is not null)
            .Where(tour => from is null || tour.Price >= from)
            .Where(tour => to is null || tour.Price <= to)
            .ToList();
    }

    private static List<PublishedTourDto> SortByPriceDiscountOrRating(List<PublishedTourDto> tours, TourSort? sort)
    {
        // Tours without a price go last in both directions, and so do tours without a discount. The sort
        // is stable, so tours with the same price or discount keep the newest-first order they came in.
        return sort switch
        {
            TourSort.PriceAscending => tours
                .OrderBy(tour => tour.Price is null)
                .ThenBy(tour => tour.Price)
                .ToList(),
            TourSort.PriceDescending => tours
                .OrderBy(tour => tour.Price is null)
                .ThenByDescending(tour => tour.Price)
                .ToList(),
            TourSort.HighestDiscount => tours
                .OrderBy(tour => tour.DiscountPercent is null)
                .ThenByDescending(tour => tour.DiscountPercent)
                .ToList(),
            // Without a chosen sort, a search with a departure puts complete stories first and incomplete
            // ones last; without a departure no tour has a rating, so the newest-first order stays.
            null => tours
                .OrderBy(tour => tour.StoryRating)
                .ToList(),
            _ => tours
        };
    }

    // Payment returns every bought product, so IDs that are not tours of this module, and any repeats,
    // are dropped here. The pin is the first key point, because the tourist has bought the whole tour.
    public async Task<List<PurchasedTourDto>> GetPurchasedAsync(Guid touristId)
    {
        var purchasedIds = await _paymentApi.GetPurchasedEntityIdsAsync(touristId);
        var tours = await _tourReadRepository.GetPurchasedAsync(purchasedIds.Distinct().ToList());
        var locations = await _tourReadRepository.GetFirstKeyPointLocationsAsync(tours.Select(tour => tour.Id).ToList());
        var inProgressTourId = await _executionReadRepository.GetInProgressTourIdAsync(touristId);
        var lastCompletedIds = await _executionReadRepository.GetLastCompletedExecutionIdsAsync(touristId);
        return tours
            .Select(tour => new PurchasedTourDto(tour, locations[tour.Id], tour.Id == inProgressTourId,
                lastCompletedIds.TryGetValue(tour.Id, out var executionId) ? executionId : null))
            .ToList();
    }

    // An archived tour is out of the offer, so only its buyers can still open it; for everyone else
    // it does not exist.
    public async Task<TourDetailsDto> GetDetailsAsync(Guid tourId, Guid viewerId)
    {
        var isPurchased = await _paymentApi.HasPurchasedAsync(viewerId, tourId);
        var tour = await _tourReadRepository.GetDetailsAsync(tourId, includeArchived: isPurchased)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");
        var inProgressTourId = await _executionReadRepository.GetInProgressTourIdAsync(viewerId);
        var prices = await _paymentApi.GetPricesWithDiscountsByEntityIdsAsync([tourId]);
        var price = PriceForViewer(prices[tourId], tour.AuthorId, viewerId);
        tour = tour with
        {
            Price = price?.Price,
            RegularPrice = price?.RegularPrice,
            DiscountPercent = price?.DiscountPercent,
            IsPurchased = isPurchased,
            IsInProgress = tour.Id == inProgressTourId,
        };

        // The author sees the whole tour, secrets included.
        if (tour.AuthorId == viewerId)
        {
            return tour;
        }

        // A buyer sees every key point, and everyone else only the key points open without
        // purchase. Neither sees a secret: a secret is revealed only when the tourist reaches
        // its key point while going through the tour.
        var visibleKeyPoints = tour.KeyPoints
            .Where(keyPoint => isPurchased || keyPoint.IsVisibleWithoutPurchase)
            .Select(keyPoint => keyPoint with { Secret = null })
            .ToList();
        return tour with { KeyPoints = visibleKeyPoints };
    }
}
