using Exploration.Domain.Tours;
using Games.Contracts;
using DomainChallengeKind = Exploration.Domain.Tours.ChallengeKind;
using GamesChallengeKind = Games.Contracts.ChallengeKind;

namespace Exploration.Application.Tours;

// Domain keeps its own KeyPointChallenge because it cannot reference Games.Contracts, so a challenge
// that Games reports is turned into the module's own value before it is compared or handed to Tour,
// and a bound challenge is turned back into Games' reference before Games is asked about it.
public static class GamesChallenges
{
    public static KeyPointChallenge ToKeyPointChallenge(ChallengeReference challenge)
    {
        var kind = challenge.Kind switch
        {
            GamesChallengeKind.Quiz => DomainChallengeKind.Quiz,
            GamesChallengeKind.LocationChallenge => DomainChallengeKind.LocationChallenge,
            _ => throw new ArgumentOutOfRangeException(nameof(challenge))
        };
        return new KeyPointChallenge(kind, challenge.Id);
    }

    public static ChallengeReference ToChallengeReference(KeyPointChallenge challenge)
    {
        var kind = challenge.Kind switch
        {
            DomainChallengeKind.Quiz => GamesChallengeKind.Quiz,
            DomainChallengeKind.LocationChallenge => GamesChallengeKind.LocationChallenge,
            _ => throw new ArgumentOutOfRangeException(nameof(challenge))
        };
        return new ChallengeReference(kind, challenge.ChallengeId);
    }
}
