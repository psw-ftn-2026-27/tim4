namespace Exploration.Application.TourExecutions;

// The state of a key point's chapter in the story of the tour, for the session in progress.
public enum StoryState
{
    NotReached,
    NoChallenge,
    Locked,
    Unlocked
}
