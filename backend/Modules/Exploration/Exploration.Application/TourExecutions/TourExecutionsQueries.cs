using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Games.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecutions;

public sealed class TourExecutionsQueries
{
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly IGamesApi _gamesApi;

    public TourExecutionsQueries(ITourExecutionRepository executionRepository,
        ITourExecutionReadRepository executionReadRepository, IGamesApi gamesApi)
    {
        _executionRepository = executionRepository;
        _executionReadRepository = executionReadRepository;
        _gamesApi = gamesApi;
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
        var keyPoints = new List<ActiveKeyPointDto>();
        foreach (var keyPoint in tour.KeyPoints)
        {
            var state = StoryStateOf(execution, keyPoint);
            // Only a locked chapter shows its challenge, so only for it Games is asked for the name.
            var challenge = state == StoryState.Locked ? await DescribeAsync(keyPoint) : null;
            keyPoints.Add(new ActiveKeyPointDto(keyPoint.Id, keyPoint.Name, keyPoint.Latitude, keyPoint.Longitude, state, challenge));
        }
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

    private async Task<ExecutedTourDto> GetExecutedTourAsync(TourExecution execution)
    {
        return await _executionReadRepository.GetExecutedTourAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");
    }

    private static StoryState StoryStateOf(TourExecution execution, ExecutedKeyPointDto keyPoint)
    {
        if (!execution.HasReached(keyPoint.Id))
        {
            return StoryState.NotReached;
        }
        if (keyPoint.Challenge is null)
        {
            return StoryState.NoChallenge;
        }
        return execution.HasUnlocked(keyPoint.Id) ? StoryState.Unlocked : StoryState.Locked;
    }

    // The name comes from the same search as when the challenge was bound, so the contract with Games
    // stays as it is. A challenge Games no longer reports near the key point keeps no name.
    private async Task<KeyPointChallengeDto> DescribeAsync(ExecutedKeyPointDto keyPoint)
    {
        var bound = keyPoint.Challenge!;
        var challenge = new KeyPointChallenge(bound.Kind, bound.ChallengeId);
        var nearby = await _gamesApi.FindActiveChallengesNearAsync(
            keyPoint.Latitude, keyPoint.Longitude, KeyPointChallenge.MaximumDistanceInMeters);
        var found = nearby.FirstOrDefault(near => GamesChallenges.ToKeyPointChallenge(near.Challenge) == challenge);
        return bound with { Name = found?.Name, IsAvailable = found is not null };
    }

    // Key points are reached in tour order, so tour order is also the order they were reached in.
    private static List<ReachedKeyPointDto> ReachedKeyPoints(TourExecution execution, ExecutedTourDto tour)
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
