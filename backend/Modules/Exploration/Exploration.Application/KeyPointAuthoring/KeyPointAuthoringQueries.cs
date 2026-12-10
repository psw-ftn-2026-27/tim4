using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Games.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.KeyPointAuthoring;

public sealed class KeyPointAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly IGamesApi _gamesApi;

    public KeyPointAuthoringQueries(ITourReadRepository tourReadRepository, IGamesApi gamesApi)
    {
        _tourReadRepository = tourReadRepository;
        _gamesApi = gamesApi;
    }

    public async Task<List<KeyPointDto>> GetByTourAsync(Guid tourId, Guid authorId)
    {
        var keyPoints = await GetKeyPointsAsync(tourId, authorId);

        // The read repository knows only which challenge is bound; its name, and whether it is still
        // active and near enough, come from Games.
        var shown = new List<KeyPointDto>();
        foreach (var keyPoint in keyPoints)
        {
            shown.Add(keyPoint.Challenge is null ? keyPoint : keyPoint with { Challenge = await DescribeAsync(keyPoint) });
        }
        return shown;
    }

    public async Task<KeyPointWithDetailsDto> GetDetailsAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        return await _tourReadRepository.GetKeyPointDetailsOfAuthoredTourAsync(tourId, keyPointId, authorId)
            ?? throw new NotFoundException($"Key point {keyPointId} of tour {tourId} does not exist.");
    }

    // Active challenges near the key point, nearest first, without the ones bound to other key points
    // of the tour.
    public async Task<List<ChallengeSuggestionDto>> GetChallengeSuggestionsAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        var keyPoints = await GetKeyPointsAsync(tourId, authorId);
        var keyPoint = keyPoints.SingleOrDefault(point => point.Id == keyPointId)
            ?? throw new NotFoundException($"Key point {keyPointId} of tour {tourId} does not exist.");
        var boundElsewhere = keyPoints
            .Where(point => point.Id != keyPointId && point.Challenge is not null)
            .Select(point => new KeyPointChallenge(point.Challenge!.Kind, point.Challenge.ChallengeId))
            .ToList();

        var nearby = await FindNearbyAsync(keyPoint);

        return nearby
            .Select(found => new { Challenge = GamesChallenges.ToKeyPointChallenge(found.Challenge), found.Name, found.DistanceInMeters })
            .Where(found => !boundElsewhere.Contains(found.Challenge))
            .Select(found => new ChallengeSuggestionDto(found.Challenge.Kind, found.Challenge.ChallengeId, found.Name, found.DistanceInMeters))
            .ToList();
    }

    private async Task<List<KeyPointDto>> GetKeyPointsAsync(Guid tourId, Guid authorId)
    {
        return await _tourReadRepository.GetKeyPointsOfAuthoredTourAsync(tourId, authorId)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");
    }

    private async Task<KeyPointChallengeDto> DescribeAsync(KeyPointDto keyPoint)
    {
        var bound = keyPoint.Challenge!;
        var challenge = new KeyPointChallenge(bound.Kind, bound.ChallengeId);
        var nearby = await FindNearbyAsync(keyPoint);
        var found = nearby.FirstOrDefault(near => GamesChallenges.ToKeyPointChallenge(near.Challenge) == challenge);
        return bound with { Name = found?.Name, IsAvailable = found is not null };
    }

    private Task<IReadOnlyList<NearbyChallenge>> FindNearbyAsync(KeyPointDto keyPoint) =>
        _gamesApi.FindActiveChallengesNearAsync(keyPoint.Latitude, keyPoint.Longitude, KeyPointChallenge.MaximumDistanceInMeters);
}
