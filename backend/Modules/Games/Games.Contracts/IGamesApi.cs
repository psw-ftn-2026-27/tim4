namespace Games.Contracts;

public interface IGamesApi
{
    // Published challenges within the inclusive radius, ordered by distance in meters.
    Task<IReadOnlyList<NearbyChallenge>> FindActiveChallengesNearAsync(
        double latitude, double longitude, double radiusInMeters);

    // An unknown or deleted challenge is inactive.
    Task<bool> IsChallengeActiveAsync(ChallengeReference challenge);

    // Completion includes any finished attempt by this player, regardless of when it was finished.
    // An unknown or deleted challenge returns false for both flags.
    Task<ChallengeProgress> GetChallengeProgressAsync(ChallengeReference challenge, Guid playerId);
}
