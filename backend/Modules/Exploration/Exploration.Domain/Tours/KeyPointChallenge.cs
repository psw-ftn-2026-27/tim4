using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// A challenge from Games that a key point is bound to, identified by its kind and its ID in Games.
public sealed record KeyPointChallenge
{
    // A bound challenge must be active and at most this far from its key point.
    public const double MaximumDistanceInMeters = 1000;

    public ChallengeKind Kind { get; private init; }
    public Guid ChallengeId { get; private init; }

    private KeyPointChallenge() { }

    public KeyPointChallenge(ChallengeKind kind, Guid challengeId)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("Izazov mora biti kviz ili lokacijski izazov.");
        }
        if (challengeId == Guid.Empty)
        {
            throw new DomainException("Izazov mora imati identifikator.");
        }

        Kind = kind;
        ChallengeId = challengeId;
    }
}
