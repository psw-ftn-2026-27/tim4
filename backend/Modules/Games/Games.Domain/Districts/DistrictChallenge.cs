namespace Games.Domain.Districts;

public sealed class DistrictChallenge
{
    public Guid ChallengeId { get; private set; }

    private DistrictChallenge() { }

    internal DistrictChallenge(Guid challengeId)
    {
        ChallengeId = challengeId;
    }
}
