using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourReplanning;

public sealed class TourReplanningService
{
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly PathPlanning _pathPlanning;
    private readonly INotificationsApi _notificationsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TourReplanningService(ITourExecutionRepository executionRepository,
        ITourExecutionReadRepository executionReadRepository, ITourRepository tourRepository,
        PathPlanning pathPlanning, INotificationsApi notificationsApi, IUnitOfWork unitOfWork)
    {
        _executionRepository = executionRepository;
        _executionReadRepository = executionReadRepository;
        _tourRepository = tourRepository;
        _pathPlanning = pathPlanning;
        _notificationsApi = notificationsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task<ReplanningResultDto> ReportClosedAsync(Guid touristId, ReportClosedDto dto)
    {
        var execution = await GetInProgressAsync(touristId);
        var tour = await GetTourAsync(execution);
        var now = LocalNow(dto.Moment);
        var reports = await GetLastDayReportsAsync(tour.Id, now);

        var newPlan = _pathPlanning.PlanRest(tour, execution, [dto.PlaceId], now);
        execution.ReportClosed(dto.PlaceId, newPlan, now);
        await _unitOfWork.SaveChangesAsync();

        // The author hears only about the first report of a place in one day.
        if (!reports.Any(report => report.PlaceId == dto.PlaceId && report.IsFromDayOf(now)))
        {
            await _notificationsApi.SendAsync(tour.AuthorId, NotificationType.Announcement,
                "Prijavljeno je zatvoreno mesto",
                $"Turista je prijavio da je mesto „{tour.NameOf(dto.PlaceId)}” na vašoj turi „{tour.Name}” zatvoreno. Proverite njegovu dostupnost, a po potrebi ga zatvorite do daljnjeg.",
                $"/exploration/mine/{tour.Id}/availability");
        }
        return new ReplanningResultDto(execution.Status);
    }

    // Only a place another tourist reported is closed for the session. A place the author changed follows
    // the latest conditions of the tour, so it can return if the author opens it again.
    public async Task<ReplanningResultDto> AcceptPlanChangeAsync(Guid touristId, PlanChangeDto dto)
    {
        var execution = await GetInProgressAsync(touristId);
        var tour = await GetTourAsync(execution);
        var now = LocalNow(dto.Moment);
        var reports = await GetLastDayReportsAsync(tour.Id, now);

        var reportedPlaceIds = _pathPlanning.FindWarnings(tour, execution, reports, now)
            .Where(warning => warning.Cause == PlanChangeCause.TouristReport && dto.PlaceIds.Contains(warning.PlaceId))
            .Select(warning => warning.PlaceId)
            .ToList();
        var newPlan = _pathPlanning.PlanRest(tour, execution, reportedPlaceIds, now);
        execution.AcceptPlanChange(reportedPlaceIds, newPlan, now);
        await _unitOfWork.SaveChangesAsync();
        return new ReplanningResultDto(execution.Status);
    }

    public async Task KeepPlanAsync(Guid touristId, PlanChangeDto dto)
    {
        var execution = await GetInProgressAsync(touristId);
        var tour = await GetTourAsync(execution);
        var now = LocalNow(dto.Moment);
        var reports = await GetLastDayReportsAsync(tour.Id, now);

        var declined = _pathPlanning.FindWarnings(tour, execution, reports, now)
            .Where(warning => dto.PlaceIds.Contains(warning.PlaceId))
            .ToList();
        execution.KeepPlan(declined, now);
        await _unitOfWork.SaveChangesAsync();
    }

    // The server can run in another time zone, so now is moved to the tourist's offset.
    private static DateTimeOffset LocalNow(DateTimeOffset moment) =>
        DateTimeOffset.UtcNow.ToOffset(moment.Offset);

    // One local day is never longer than the last 24 hours; the domain picks the reports of that day.
    private Task<List<PlaceReport>> GetLastDayReportsAsync(Guid tourId, DateTimeOffset now) =>
        _executionReadRepository.GetPlaceReportsAsync([tourId], now.UtcDateTime.AddDays(-1));

    private async Task<TourExecution> GetInProgressAsync(Guid touristId)
    {
        return await _executionRepository.GetInProgressByTouristAsync(touristId)
            ?? throw new NotFoundException("Nemate turu u toku.");
    }

    private async Task<Tour> GetTourAsync(TourExecution execution)
    {
        return await _tourRepository.GetByIdAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");
    }
}
