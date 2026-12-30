namespace Exploration.Application.TourExecutions;

// The state of a key point's chapter in the story of the tour, for the session in progress. NoChallenge also
// means a challenge the session does not ask for: at the last stop of the plan, or at a replaced key point.
public enum StoryState
{
    NotReached,
    NoChallenge,
    Locked,
    Unlocked
}
