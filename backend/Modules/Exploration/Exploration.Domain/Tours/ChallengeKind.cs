namespace Exploration.Domain.Tours;

// The module's own copy of the kinds of challenges in Games, because Domain cannot reference Games.Contracts.
public enum ChallengeKind
{
    Quiz,
    LocationChallenge
}
