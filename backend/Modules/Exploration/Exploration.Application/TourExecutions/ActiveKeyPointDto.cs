using Exploration.Application.Tours;

namespace Exploration.Application.TourExecutions;

// A key point of the tour in progress, with the state of its chapter in the story of the tour. For a key
// point the plan replaces, PlaceId, Name, Latitude, and Longitude are those of its alternative; otherwise
// PlaceId is the same as Id.
// Challenge is set only for a locked chapter; its Name is null when Games no longer reports the
// challenge as active near the key point.
public sealed record ActiveKeyPointDto(
    Guid Id,
    Guid PlaceId,
    string Name,
    double Latitude,
    double Longitude,
    StoryState StoryState,
    KeyPointChallengeDto? Challenge);
