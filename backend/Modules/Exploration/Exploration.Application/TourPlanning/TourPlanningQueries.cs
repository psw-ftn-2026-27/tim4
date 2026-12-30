using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourPlanning;

public sealed class TourPlanningQueries
{
    private readonly ITourRepository _tourRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly PathPlanning _pathPlanning;
    private readonly IPaymentApi _paymentApi;

    public TourPlanningQueries(ITourRepository tourRepository, ITourExecutionReadRepository executionReadRepository,
        PathPlanning pathPlanning, IPaymentApi paymentApi)
    {
        _tourRepository = tourRepository;
        _executionReadRepository = executionReadRepository;
        _pathPlanning = pathPlanning;
        _paymentApi = paymentApi;
    }

    // The plan is derived by a domain service from the tour, so the aggregate is loaded; nothing is saved.
    public async Task<TourPlanDto> GetPlanAsync(Guid tourId, Guid touristId, TourPlanRequestDto request)
    {
        var isPurchased = await _paymentApi.HasPurchasedAsync(touristId, tourId);
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || !IsVisible(tour, isPurchased))
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        // The server can run in another time zone, so now is moved to the tourist's offset.
        var now = DateTimeOffset.UtcNow.ToOffset(request.Departure.Offset).DateTime;
        var plan = _pathPlanning.PlanFor(tour, new Departure(request.Departure.DateTime, request.Transport, now),
            request.OmittedPlaceIds ?? []);
        var missing = MissingKeyPointsDto.Of(plan, isPurchased || tour.AuthorId == touristId);
        return new TourPlanDto(plan.Rating, missing, isPurchased ? await DetailsAsync(plan, tour, touristId, request.Departure) : null);
    }

    // The same visibility as the details of a tour: an archived tour exists only for its buyers.
    private static bool IsVisible(Tour tour, bool isPurchased) =>
        tour.Status == TourStatus.Published || (isPurchased && tour.Status == TourStatus.Archived);

    private async Task<TourPlanDetailsDto> DetailsAsync(TourPlan plan, Tour tour, Guid touristId, DateTimeOffset departure)
    {
        // A report is valid only on its day, so a later departure has none.
        var recentReports = await _executionReadRepository.GetPlaceReportsAsync([tour.Id], DateTime.UtcNow.AddDays(-1));
        var reports = plan.Stops
            .SelectMany(stop => recentReports
                .Where(report => report.PlaceId == stop.VisitedPlaceId
                    && report.TouristId != touristId
                    && report.IsFromDayOf(departure))
                .OrderByDescending(report => report.ReportedAt)
                .Take(1))
            .Select(report => new PlaceReportDto(report.PlaceId, tour.NameOf(report.PlaceId), report.ReportedAt))
            .ToList();
        return new TourPlanDetailsDto(
            plan.Departure,
            plan.Transport,
            (int)Math.Round(plan.Duration.TotalMinutes, MidpointRounding.AwayFromZero),
            plan.Stops
                .Select(stop => new PlannedStopDto(
                    stop.KeyPoint.Id,
                    stop.KeyPoint.Name,
                    stop.KeyPoint.IsSecondary,
                    stop.Arrival,
                    stop.KeyPointArrival,
                    stop.Outcome,
                    stop.Reason,
                    stop.Alternative?.Name,
                    stop.VisitedLocation is null
                        ? null
                        : new LocationDto(stop.VisitedLocation.Latitude, stop.VisitedLocation.Longitude)))
                .ToList(),
            reports);
    }
}
