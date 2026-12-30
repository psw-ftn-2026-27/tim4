namespace Games.Domain.Districts;

public sealed class DistrictCompletion
{
    public Guid PlayerId { get; private set; }
    public Guid ChallengeId { get; private set; }
    public DateTime CompletedAtUtc { get; private set; }

    private DistrictCompletion() { }

    internal DistrictCompletion(Guid playerId, Guid challengeId, DateTime completedAtUtc)
    {
        PlayerId = playerId;
        ChallengeId = challengeId;
        CompletedAtUtc = completedAtUtc;
    }
}
