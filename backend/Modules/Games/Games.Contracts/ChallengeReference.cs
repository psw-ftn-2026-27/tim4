namespace Games.Contracts;

public enum ChallengeKind
{
    Quiz,
    LocationChallenge
}

public sealed record ChallengeReference(ChallengeKind Kind, Guid Id);

public sealed record NearbyChallenge(ChallengeReference Challenge, string Name, double DistanceInMeters);

public sealed record ChallengeProgress(bool IsActive, bool IsCompleted);
