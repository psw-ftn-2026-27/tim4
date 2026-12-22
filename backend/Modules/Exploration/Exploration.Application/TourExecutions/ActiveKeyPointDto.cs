using Exploration.Application.Tours;

namespace Exploration.Application.TourExecutions;

// A key point of the tour in progress, with the state of its chapter in the story of the tour.
// Challenge is set only for a locked chapter; its Name is null when Games no longer reports the
// challenge as active near the key point.
public sealed record ActiveKeyPointDto(
    Guid Id,
    string Name,
    double Latitude,
    double Longitude,
    StoryState StoryState,
    KeyPointChallengeDto? Challenge);
