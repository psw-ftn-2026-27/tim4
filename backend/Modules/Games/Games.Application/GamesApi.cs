using Games.Application.ChallengeAvailability;
using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Contracts;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Application;

public sealed class GamesApi : IGamesApi
{
    private readonly IQuizReadRepository _quizzes;
    private readonly ILocationChallengeReadRepository _locationChallenges;

    public GamesApi(IQuizReadRepository quizzes, ILocationChallengeReadRepository locationChallenges)
    {
        _quizzes = quizzes;
        _locationChallenges = locationChallenges;
    }

    public async Task<IReadOnlyList<NearbyChallenge>> FindActiveChallengesNearAsync(
        double latitude, double longitude, double radiusInMeters)
    {
        if (!double.IsFinite(latitude) || !double.IsFinite(longitude) ||
            !double.IsFinite(radiusInMeters) || radiusInMeters < 0)
        {
            throw new DomainException("Coordinates must be finite and the search radius must be finite and non-negative.");
        }

        var origin = new Location(latitude, longitude);
        var quizzes = await _quizzes.GetPublishedLocationsAsync();
        var locations = await _locationChallenges.GetPublishedLocationsAsync();

        return quizzes.Select(quiz => ToNearbyChallenge(quiz, ChallengeKind.Quiz, origin))
            .Concat(locations.Select(location => ToNearbyChallenge(location, ChallengeKind.LocationChallenge, origin)))
            .Where(challenge => challenge.DistanceInMeters <= radiusInMeters)
            .OrderBy(challenge => challenge.DistanceInMeters)
            .ThenBy(challenge => challenge.Challenge.Kind)
            .ThenBy(challenge => challenge.Challenge.Id)
            .ToList();
    }

    public Task<bool> IsChallengeActiveAsync(ChallengeReference challenge)
    {
        return challenge.Kind switch
        {
            ChallengeKind.Quiz => _quizzes.IsPublishedAsync(challenge.Id),
            ChallengeKind.LocationChallenge => _locationChallenges.IsPublishedAsync(challenge.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(challenge))
        };
    }

    public async Task<ChallengeProgress> GetChallengeProgressAsync(ChallengeReference challenge, Guid playerId)
    {
        var progress = challenge.Kind switch
        {
            ChallengeKind.Quiz => await _quizzes.GetPlayerProgressAsync(challenge.Id, playerId),
            ChallengeKind.LocationChallenge => await _locationChallenges.GetPlayerProgressAsync(challenge.Id, playerId),
            _ => throw new ArgumentOutOfRangeException(nameof(challenge))
        };

        return new ChallengeProgress(progress.IsActive, progress.IsCompleted);
    }

    private static NearbyChallenge ToNearbyChallenge(
        ChallengeLocationDto challenge, ChallengeKind kind, Location origin)
    {
        var distance = origin.DistanceInMetersTo(new Location(challenge.Latitude, challenge.Longitude));
        return new NearbyChallenge(new ChallengeReference(kind, challenge.Id), challenge.Name, distance);
    }
}
