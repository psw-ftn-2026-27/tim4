namespace Exploration.Domain.TourExecutions;

// How the story of a key point with a challenge was unlocked: by solving the challenge, or without
// solving because the challenge is no longer active.
public enum StoryUnlockMethod
{
    Solving,
    ChallengeInactive
}
