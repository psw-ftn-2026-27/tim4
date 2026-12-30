using Exploration.Application.AlternativeAuthoring;
using Exploration.Application.AvailabilityAuthoring;
using Exploration.Application.KeyPointAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Exploration.Infrastructure.Persistence.Tours;

internal sealed class TourReadRepository : ITourReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<TourDto>> GetByAuthorAsync(Guid authorId)
    {
        return ProjectToDtos(_dbContext.Tours.Where(tour => tour.AuthorId == authorId)).ToListAsync();
    }

    public async Task<PageResult<TourDto>> GetPublishedAsync(PublishedTourSearchDto search, int page, int pageSize)
    {
        var published = Filter(_dbContext.Tours.Where(tour => tour.Status == TourStatus.Published), search);
        var ordered = Sort(published, search.Sort);

        var totalCount = await published.CountAsync();
        var items = await ProjectToDtos(ordered)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<TourDto>(items, totalCount);
    }

    public Task<List<TourDto>> GetAllPublishedAsync(PublishedTourSearchDto search)
    {
        var published = Filter(_dbContext.Tours.Where(tour => tour.Status == TourStatus.Published), search);
        return ProjectToDtos(Sort(published, search.Sort)).ToListAsync();
    }

    public async Task<Dictionary<Guid, List<LocationDto>>> GetVisibleKeyPointLocationsAsync(List<Guid> tourIds)
    {
        var tours = await _dbContext.Tours
            .Where(tour => tourIds.Contains(tour.Id))
            .Select(tour => new
            {
                tour.Id,
                KeyPoints = tour.KeyPoints
                    .Select(keyPoint => new
                    {
                        keyPoint.IsVisibleWithoutPurchase,
                        keyPoint.Location.Latitude,
                        keyPoint.Location.Longitude
                    })
                    .ToList()
            })
            .ToListAsync();

        // The key points are filtered here, after loading, so they keep the order of the tour.
        return tours.ToDictionary(
            tour => tour.Id,
            tour => tour.KeyPoints
                .Where(keyPoint => keyPoint.IsVisibleWithoutPurchase)
                .Select(keyPoint => new LocationDto(keyPoint.Latitude, keyPoint.Longitude))
                .ToList());
    }

    public Task<List<TourDto>> GetPurchasedAsync(List<Guid> tourIds)
    {
        var tours = _dbContext.Tours
            .Where(tour => tourIds.Contains(tour.Id)
                && (tour.Status == TourStatus.Published || tour.Status == TourStatus.Archived))
            .OrderBy(tour => tour.Name)
            .ThenBy(tour => tour.Id);
        return ProjectToDtos(tours).ToListAsync();
    }

    public async Task<Dictionary<Guid, LocationDto>> GetFirstKeyPointLocationsAsync(List<Guid> tourIds)
    {
        var tours = await _dbContext.Tours
            .Where(tour => tourIds.Contains(tour.Id))
            .Select(tour => new
            {
                tour.Id,
                Locations = tour.KeyPoints
                    .Select(keyPoint => new LocationDto(keyPoint.Location.Latitude, keyPoint.Location.Longitude))
                    .ToList()
            })
            .ToListAsync();

        // The first key point is taken here, after loading, so it is the first in tour order. A published
        // or archived tour always has key points, because a tour is published only with them and they
        // cannot change afterwards.
        return tours.ToDictionary(tour => tour.Id, tour => tour.Locations.First());
    }

    public Task<TourDetailsDto?> GetDetailsAsync(Guid tourId, bool includeArchived)
    {
        return _dbContext.Tours
            .Where(tour => tour.Id == tourId
                && (tour.Status == TourStatus.Published || (includeArchived && tour.Status == TourStatus.Archived)))
            .Select(tour => new TourDetailsDto(
                tour.Id,
                tour.AuthorId,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                tour.Tags,
                tour.LengthInKm,
                tour.TransportTimes
                    .Select(time => new TransportTimeDto(time.Transport, time.Minutes))
                    .ToList(),
                tour.KeyPoints
                    .Select(keyPoint => new TourKeyPointDto(
                        keyPoint.Id,
                        keyPoint.Name,
                        keyPoint.Description,
                        keyPoint.ImageAddress,
                        keyPoint.Secret,
                        keyPoint.Location.Latitude,
                        keyPoint.Location.Longitude,
                        keyPoint.IsVisibleWithoutPurchase))
                    .ToList(),
                // Prices and purchases live in Payment and sessions in their own aggregate, so the
                // queries class fills these in.
                null,
                null,
                null,
                false,
                false))
            .SingleOrDefaultAsync();
    }

    public async Task<List<KeyPointDto>?> GetKeyPointsOfAuthoredTourAsync(Guid tourId, Guid authorId)
    {
        var keyPoints = await GetWholeKeyPointsOfAuthoredTourAsync(tourId, authorId);

        return keyPoints?
            .Select(keyPoint => new KeyPointDto(
                keyPoint.Id,
                keyPoint.Name,
                keyPoint.Description,
                keyPoint.ImageAddress,
                keyPoint.Secret,
                keyPoint.Location.Latitude,
                keyPoint.Location.Longitude,
                keyPoint.IsVisibleWithoutPurchase,
                keyPoint.IsSecondary,
                keyPoint.Details.Count,
                // Games fills in the name and availability in the queries class.
                keyPoint.Challenge is null
                    ? null
                    : new KeyPointChallengeDto(keyPoint.Challenge.Kind, keyPoint.Challenge.ChallengeId, null, false)))
            .ToList();
    }

    public async Task<KeyPointWithDetailsDto?> GetKeyPointDetailsOfAuthoredTourAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        // The details are read as the whole JSON array of the key point and mapped here, after loading,
        // because a detail's number is its place in that array. Picking single fields of the details in
        // SQL would unpack the array into rows, and the query would no longer guarantee their order.
        // Reading owned JSON entities without their tour requires a query without tracking.
        var tour = await _dbContext.Tours
            .AsNoTracking()
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => new
            {
                tour.Status,
                KeyPoints = tour.KeyPoints
                    .Where(keyPoint => keyPoint.Id == keyPointId)
                    .Select(keyPoint => new { keyPoint.Name, keyPoint.ImageAddress, keyPoint.Details })
                    .ToList()
            })
            .SingleOrDefaultAsync();

        var keyPoint = tour?.KeyPoints.SingleOrDefault();
        if (tour is null || keyPoint is null)
        {
            return null;
        }

        return new KeyPointWithDetailsDto(
            keyPoint.Name,
            keyPoint.ImageAddress,
            tour.Status,
            // Null for a key point stored before details existed.
            (keyPoint.Details ?? [])
                .Select(detail => new KeyPointDetailDto(
                    detail.Id,
                    detail.Name,
                    detail.Story,
                    detail.Frame.Left,
                    detail.Frame.Top,
                    detail.Frame.Width,
                    detail.Frame.Height))
                .ToList());
    }

    public async Task<List<KeyPointAvailabilityDto>?> GetAvailabilityOfAuthoredTourAsync(Guid tourId, Guid authorId)
    {
        var keyPoints = await GetWholeKeyPointsOfAuthoredTourAsync(tourId, authorId);

        return keyPoints?
            .Select(keyPoint => new KeyPointAvailabilityDto(
                keyPoint.Id,
                keyPoint.Name,
                keyPoint.IsSecondary,
                ToDto(keyPoint.Availability),
                keyPoint.Alternatives
                    .Select(alternative => new AlternativeAvailabilityDto(
                        alternative.Id,
                        alternative.Name,
                        ToDto(alternative.Availability),
                        // Reports live in the sessions, so the queries class fills them in.
                        0,
                        null))
                    .ToList(),
                0,
                null))
            .ToList();
    }

    public async Task<List<AlternativeDto>?> GetAlternativesOfAuthoredTourAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        var keyPoints = await GetWholeKeyPointsOfAuthoredTourAsync(tourId, authorId);

        return keyPoints?
            .SingleOrDefault(keyPoint => keyPoint.Id == keyPointId)?
            .Alternatives
            .Select(alternative => new AlternativeDto(
                alternative.Id,
                alternative.Name,
                alternative.Location.Latitude,
                alternative.Location.Longitude,
                alternative.Story))
            .ToList();
    }

    // The key points are read as the whole JSON array and mapped after loading, for the reasons given
    // in GetKeyPointDetailsOfAuthoredTourAsync. Key points stored before availability, marks, and
    // alternatives existed have none of them in their JSON: KeyPoint supplies the defaults, while
    // picking IsSecondary in SQL would fail on the missing value.
    private async Task<IReadOnlyList<KeyPoint>?> GetWholeKeyPointsOfAuthoredTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _dbContext.Tours
            .AsNoTracking()
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => new { tour.KeyPoints })
            .SingleOrDefaultAsync();

        return tour?.KeyPoints;
    }

    private static AvailabilityDto ToDto(Availability availability) =>
        new(
            availability.Seasons.Select(season => new SeasonDto(season.StartMonth, season.StartDay, season.EndMonth, season.EndDay)).ToList(),
            availability.OpeningHours.Select(hours => new OpeningHoursDto(hours.Day, hours.Start, hours.End)).ToList(),
            availability.IsTemporarilyClosed);

    private static IQueryable<Tour> Filter(IQueryable<Tour> tours, PublishedTourSearchDto search)
    {
        if (!string.IsNullOrWhiteSpace(search.Name))
        {
            var name = search.Name.ToLower();
            tours = tours.Where(tour => tour.Name.ToLower().Contains(name));
        }
        var difficulties = search.Difficulties ?? [];
        if (difficulties.Count > 0)
        {
            tours = tours.Where(tour => difficulties.Contains(tour.Difficulty));
        }
        var lowerTags = (search.Tags ?? [])
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.ToLower())
            .ToList();
        if (lowerTags.Count > 0)
        {
            tours = tours.Where(tour => tour.Tags.Any(tourTag => lowerTags.Contains(tourTag.ToLower())));
        }
        if (search.Transport is not null)
        {
            var transport = search.Transport.Value;
            tours = tours.Where(tour => tour.TransportTimes.Any(time => time.Transport == transport));
        }
        var lengthFrom = search.LengthFrom;
        var lengthTo = search.LengthTo;
        // Bounds entered in the wrong order are swapped, so 5 to 2 km means 2 to 5 km.
        if (lengthFrom > lengthTo)
        {
            (lengthFrom, lengthTo) = (lengthTo, lengthFrom);
        }
        if (lengthFrom is not null)
        {
            tours = tours.Where(tour => tour.LengthInKm >= lengthFrom);
        }
        if (lengthTo is not null)
        {
            tours = tours.Where(tour => tour.LengthInKm <= lengthTo);
        }
        return tours;
    }

    // Sorting by price or discount happens in TourBrowsingQueries, because both live in Payment; here
    // such a sort leaves the tours newest first.
    private static IQueryable<Tour> Sort(IQueryable<Tour> tours, TourSort? sort)
    {
        // Difficulty is stored as text, so ordering by the column would be alphabetical
        // (Easy, Hard, Moderate). The rank below restores the order Easy, Moderate, Hard.
        return sort switch
        {
            TourSort.DifficultyAscending => tours
                .OrderBy(tour => tour.Difficulty == TourDifficulty.Easy ? 0 : tour.Difficulty == TourDifficulty.Moderate ? 1 : 2)
                .ThenByDescending(tour => tour.PublishedAt),
            TourSort.DifficultyDescending => tours
                .OrderByDescending(tour => tour.Difficulty == TourDifficulty.Easy ? 0 : tour.Difficulty == TourDifficulty.Moderate ? 1 : 2)
                .ThenByDescending(tour => tour.PublishedAt),
            _ => tours.OrderByDescending(tour => tour.PublishedAt)
        };
    }

    private static IQueryable<TourDto> ProjectToDtos(IQueryable<Tour> tours)
    {
        return tours
            .Select(tour => new TourDto(
                tour.Id,
                tour.AuthorId,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                tour.Tags,
                tour.Status,
                tour.PublishedAt,
                tour.ArchivedAt,
                tour.RecommendedGroupSize.Min,
                tour.RecommendedGroupSize.Max,
                tour.TransportTimes
                    .Select(time => new TransportTimeDto(time.Transport, time.Minutes))
                    .ToList(),
                tour.LengthInKm));
    }
}
