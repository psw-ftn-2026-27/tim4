using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecutions;

public sealed class TourExecutionsQueries
{
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly DetailFindingOverview _detailFindingOverview;

    public TourExecutionsQueries(ITourExecutionRepository executionRepository,
        ITourExecutionReadRepository executionReadRepository, ITourRepository tourRepository,
        DetailFindingOverview detailFindingOverview)
    {
        _executionRepository = executionRepository;
        _executionReadRepository = executionReadRepository;
        _tourRepository = tourRepository;
        _detailFindingOverview = detailFindingOverview;
    }

    // Null when the tourist has no tour in progress.
    public async Task<ActiveTourDto?> GetActiveAsync(Guid touristId)
    {
        var execution = await _executionRepository.GetInProgressByTouristAsync(touristId);
        if (execution is null)
        {
            return null;
        }

        var tour = await GetExecutedTourAsync(execution);
        var keyPoints = tour.KeyPoints
            .Select(keyPoint => new ActiveKeyPointDto(keyPoint.Id, keyPoint.Name, keyPoint.Latitude, keyPoint.Longitude))
            .ToList();
        var nextKeyPointId = execution.NextKeyPointId(keyPoints.Select(keyPoint => keyPoint.Id).ToList());
        return new ActiveTourDto(execution.Id, tour.TourId, tour.TourName, keyPoints, nextKeyPointId,
            execution.ReachedKeyPointCount, ReachedKeyPoints(execution, tour));
    }

    public async Task<TourExecutionDto> GetExecutionAsync(Guid touristId, Guid executionId)
    {
        var execution = await _executionRepository.GetByTouristAsync(touristId, executionId)
            ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");

        var tour = await GetExecutedTourAsync(execution);
        return new TourExecutionDto(execution.Id, tour.TourName, execution.Status, ReachedKeyPoints(execution, tour));
    }

    // The overview is derived from the sessions and their tours by a domain service, so both are
    // loaded as aggregates; nothing is saved. A tourist without sessions gets an empty overview.
    public async Task<MyDetailsDto> GetMyDetailsAsync(Guid touristId)
    {
        var executions = await _executionRepository.GetAllByTouristAsync(touristId);
        var tourIds = executions.Select(execution => execution.TourId).Distinct().ToList();
        var tours = await _tourRepository.GetByIdsAsync(tourIds);

        var summary = _detailFindingOverview.Summarize(executions, tours);
        return new MyDetailsDto(
            summary.VisitedTourCount,
            summary.FoundCount,
            summary.DetailCount,
            summary.FoundPercent,
            summary.Tours
                .Select(tour => new TourFindingDto(tour.TourId, tour.TourName, tour.ExecutionId, tour.FoundCount,
                    tour.DetailCount, tour.FoundPercent))
                .ToList(),
            summary.AverageMinutesToFind,
            summary.MostMissedTour is null
                ? null
                : new MostMissedTourDto(summary.MostMissedTour.TourId, summary.MostMissedTour.TourName,
                    summary.MostMissedTour.ExecutionId, summary.MostMissedTour.MissedCount),
            summary.LastFind is null
                ? null
                : new LastFindDto(summary.LastFind.DetailName, summary.LastFind.TourName, summary.LastFind.FoundAt));
    }

    private async Task<ExecutedTourDto> GetExecutedTourAsync(TourExecution execution)
    {
        return await _executionReadRepository.GetExecutedTourAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");
    }

    // Key points are reached in tour order, so tour order is also the order they were reached in.
    private static List<ReachedKeyPointDto> ReachedKeyPoints(TourExecution execution, ExecutedTourDto tour)
    {
        return tour.KeyPoints
            .Where(keyPoint => execution.HasReached(keyPoint.Id))
            .Select(keyPoint => new ReachedKeyPointDto(
                keyPoint.Id,
                keyPoint.Name,
                keyPoint.Secret,
                keyPoint.ImageAddress,
                keyPoint.Details
                    .Select(detail => new ReachedKeyPointDetailDto(
                        detail.Id,
                        detail.Name,
                        detail.Left,
                        detail.Top,
                        detail.Width,
                        detail.Height,
                        execution.HasFound(detail.Id),
                        // The story is revealed only once the tourist has found the detail.
                        execution.HasFound(detail.Id) ? detail.Story : null))
                    .ToList()))
            .ToList();
    }
}
