using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Games.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecutions;

public sealed class TourExecutionsQueries
{
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly DetailFindingOverview _detailFindingOverview;
    private readonly ExecutionHistory _executionHistory;
    private readonly TourResuming _tourResuming;
    private readonly StoryUnlocking _storyUnlocking;
    private readonly PathPlanning _pathPlanning;
    private readonly IGamesApi _gamesApi;
    private readonly IPaymentApi _paymentApi;

    public TourExecutionsQueries(ITourExecutionRepository executionRepository,
        ITourExecutionReadRepository executionReadRepository, ITourRepository tourRepository,
        DetailFindingOverview detailFindingOverview, ExecutionHistory executionHistory, TourResuming tourResuming,
        StoryUnlocking storyUnlocking, PathPlanning pathPlanning, IGamesApi gamesApi, IPaymentApi paymentApi)
    {
        _executionRepository = executionRepository;
        _executionReadRepository = executionReadRepository;
        _tourRepository = tourRepository;
        _detailFindingOverview = detailFindingOverview;
        _executionHistory = executionHistory;
        _tourResuming = tourResuming;
        _storyUnlocking = storyUnlocking;
        _pathPlanning = pathPlanning;
        _gamesApi = gamesApi;
        _paymentApi = paymentApi;
    }

    // Null when the tourist has no tour in progress. The rating and the warnings are derived by a domain
    // service, so the tour is also loaded as an aggregate; nothing is saved. moment is the tourist's local
    // time with its offset; without it there are no warnings.
    public async Task<ActiveTourDto?> GetActiveAsync(Guid touristId, DateTimeOffset? moment)
    {
        var execution = await _executionRepository.GetInProgressByTouristAsync(touristId);
        if (execution is null)
        {
            return null;
        }

        var tour = await GetExecutedTourAsync(execution);
        var keyPoints = new List<ActiveKeyPointDto>();
        foreach (var keyPoint in tour.KeyPoints.Where(keyPoint => !IsDropped(execution, keyPoint.Id)))
        {
            var state = StoryStateOf(execution, keyPoint);
            // Only a locked chapter shows its challenge, so only for it Games is asked for the name.
            var challenge = state == StoryState.Locked ? await DescribeAsync(keyPoint) : null;
            keyPoints.Add(new ActiveKeyPointDto(keyPoint.Id, execution.PlaceIdOf(keyPoint.Id), keyPoint.Name,
                keyPoint.Latitude, keyPoint.Longitude, state, challenge));
        }
        var nextKeyPointId = execution.NextKeyPointId(keyPoints.Select(keyPoint => keyPoint.Id).ToList());
        var aggregate = await _tourRepository.GetByIdAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");
        return new ActiveTourDto(execution.Id, tour.TourId, tour.TourName, keyPoints, nextKeyPointId,
            execution.ReachedKeyPointCount, ReachedKeyPoints(execution, tour),
            execution.Plan is null ? null : ActivePlan(aggregate, execution, execution.Plan),
            moment is null ? [] : await FindWarningsAsync(aggregate, execution, moment.Value));
    }

    public async Task<TourExecutionDto> GetExecutionAsync(Guid touristId, Guid executionId)
    {
        var execution = await _executionRepository.GetByTouristAsync(touristId, executionId)
            ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");

        var tour = await GetExecutedTourAsync(execution);
        return new TourExecutionDto(execution.Id, tour.TourName, execution.Status, ReachedKeyPoints(execution, tour),
            execution.StartedAt,
            (int)Math.Round(execution.Duration().TotalMinutes, MidpointRounding.AwayFromZero),
            execution.WalkedDistanceInKm(),
            PlannedKeyPoints(execution, tour),
            execution.WalkedPathParts()
                .Select(part => part
                    .Select(walked => new LocationDto(walked.Location.Latitude, walked.Location.Longitude))
                    .ToList())
                .ToList(),
            LeftOutKeyPoints(execution, tour));
    }

    // The history is derived from the sessions and their tours by a domain service, so both are loaded as
    // aggregates; nothing is saved. A tourist without sessions gets an empty history.
    public async Task<ExecutionHistoryDto> GetHistoryAsync(Guid touristId)
    {
        var executions = await _executionRepository.GetAllByTouristAsync(touristId);
        var tourIds = executions.Select(execution => execution.TourId).Distinct().ToList();
        var tours = await _tourRepository.GetByIdsAsync(tourIds);
        var purchasedIds = (await _paymentApi.GetPurchasedEntityIdsAsync(touristId)).ToHashSet();
        var now = DateTime.UtcNow;

        var resumableIds = executions
            .Where(execution => _tourResuming.CanResume(execution, executions, purchasedIds.Contains(execution.TourId), now))
            .Select(execution => execution.Id)
            .ToHashSet();
        var summary = _executionHistory.Summarize(executions, tours);
        return new ExecutionHistoryDto(
            summary.Executions
                .Select(past => new PastExecutionDto(past.ExecutionId, past.TourId, past.TourName, past.Status,
                    past.StartedAt, past.DurationInMinutes, past.ReachedPercent, past.WalkedKm,
                    resumableIds.Contains(past.ExecutionId)))
                .ToList(),
            summary.CompletedCount,
            summary.AbandonedCount,
            summary.CompletionPercent,
            summary.WalkedKm,
            summary.AverageCompletedMinutes,
            summary.FavoriteTags.ToList());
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

    // The tour as this session visits it: an alternative stands in place of each key point it replaces.
    private async Task<ExecutedTourDto> GetExecutedTourAsync(TourExecution execution)
    {
        var tour = await _executionReadRepository.GetExecutedTourAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");
        return tour with { KeyPoints = tour.KeyPoints.Select(keyPoint => AsVisited(execution, keyPoint)).ToList() };
    }

    private static ExecutedKeyPointDto AsVisited(TourExecution execution, ExecutedKeyPointDto keyPoint)
    {
        var alternative = keyPoint.Alternatives.SingleOrDefault(alternative => alternative.Id == execution.PlaceIdOf(keyPoint.Id));
        if (alternative is null)
        {
            return keyPoint;
        }
        return keyPoint with
        {
            Name = alternative.Name,
            Latitude = alternative.Latitude,
            Longitude = alternative.Longitude,
            Secret = alternative.Story,
            // The image and the details marked on it show the key point the tourist does not visit.
            ImageAddress = null,
            Details = []
        };
    }

    private static bool IsDropped(TourExecution execution, Guid keyPointId) =>
        execution.Plan is not null && execution.Plan.Stops.Any(stop => stop.KeyPointId == keyPointId && !stop.IsVisited);

    private ActivePlanDto ActivePlan(Tour tour, TourExecution execution, ExecutionPlan plan)
    {
        return new ActivePlanDto(
            _pathPlanning.RateStory(tour, plan),
            (int)Math.Round(execution.RemainingDuration().TotalMinutes, MidpointRounding.AwayFromZero),
            plan.Stops
                .Select(stop => new ActiveStopDto(
                    stop.KeyPointId,
                    tour.NameOf(stop.KeyPointId),
                    tour.GetKeyPoint(stop.KeyPointId).IsSecondary,
                    stop.Outcome,
                    stop.Reason,
                    stop.AlternativeId is null ? null : tour.NameOf(stop.AlternativeId.Value),
                    stop.Arrival,
                    execution.HasReached(stop.KeyPointId)))
                .ToList());
    }

    private async Task<List<PlanWarningDto>> FindWarningsAsync(Tour tour, TourExecution execution, DateTimeOffset moment)
    {
        // The server can run in another time zone, so now is moved to the tourist's offset.
        var now = DateTimeOffset.UtcNow.ToOffset(moment.Offset);
        // One local day is never longer than the last 24 hours; the domain picks the reports of that day.
        var reports = await _executionReadRepository.GetPlaceReportsAsync([tour.Id], now.UtcDateTime.AddDays(-1));
        return _pathPlanning.FindWarnings(tour, execution, reports, now)
            .Select(warning => new PlanWarningDto(warning.PlaceId, tour.NameOf(warning.PlaceId), warning.Cause,
                warning.Reason, warning.ReportedAt))
            .ToList();
    }

    private static List<LeftOutKeyPointDto> LeftOutKeyPoints(TourExecution execution, ExecutedTourDto tour)
    {
        if (execution.Plan is null)
        {
            return [];
        }
        return execution.Plan.Stops
            .Where(stop => !stop.IsVisited)
            .Select(stop => new LeftOutKeyPointDto(stop.KeyPointId,
                tour.KeyPoints.Single(keyPoint => keyPoint.Id == stop.KeyPointId).Name, stop.Reason!.Value))
            .ToList();
    }

    private StoryState StoryStateOf(TourExecution execution, ExecutedKeyPointDto keyPoint)
    {
        if (!execution.HasReached(keyPoint.Id))
        {
            return StoryState.NotReached;
        }
        if (!_storyUnlocking.NeedsUnlocking(execution, keyPoint.Id, keyPoint.Challenge is not null))
        {
            return StoryState.NoChallenge;
        }
        return execution.HasUnlocked(keyPoint.Id) ? StoryState.Unlocked : StoryState.Locked;
    }

    // Availability is asked by ID, as when the story is unlocked, so the screen and the unlocking never
    // disagree. The name comes from the same search as when the challenge was bound, so the contract
    // with Games stays as it is; an active challenge moved away from the key point keeps no name.
    private async Task<KeyPointChallengeDto> DescribeAsync(ExecutedKeyPointDto keyPoint)
    {
        var bound = keyPoint.Challenge!;
        var challenge = new KeyPointChallenge(bound.Kind, bound.ChallengeId);
        var isActive = await _gamesApi.IsChallengeActiveAsync(GamesChallenges.ToChallengeReference(challenge));
        var nearby = await _gamesApi.FindActiveChallengesNearAsync(
            keyPoint.Latitude, keyPoint.Longitude, KeyPointChallenge.MaximumDistanceInMeters);
        var found = nearby.FirstOrDefault(near => GamesChallenges.ToKeyPointChallenge(near.Challenge) == challenge);
        return bound with { Name = found?.Name, IsAvailable = isActive };
    }

    private static List<PlannedKeyPointDto> PlannedKeyPoints(TourExecution execution, ExecutedTourDto tour)
    {
        return tour.KeyPoints
            .Select(keyPoint => new PlannedKeyPointDto(keyPoint.Id, keyPoint.Name, keyPoint.Latitude, keyPoint.Longitude,
                execution.ReachedKeyPoints.SingleOrDefault(reached => reached.KeyPointId == keyPoint.Id)?.ReachedAt))
            .ToList();
    }

    // Key points are reached in tour order, so tour order is also the order they were reached in.
    private List<ReachedKeyPointDto> ReachedKeyPoints(TourExecution execution, ExecutedTourDto tour)
    {
        return tour.KeyPoints
            .Where(keyPoint => execution.HasReached(keyPoint.Id))
            .Select(keyPoint => new ReachedKeyPointDto(
                keyPoint.Id,
                keyPoint.Name,
                // The story of a key point with a challenge is revealed only once the tourist unlocks it.
                StoryStateOf(execution, keyPoint) == StoryState.Locked ? null : keyPoint.Secret,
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
