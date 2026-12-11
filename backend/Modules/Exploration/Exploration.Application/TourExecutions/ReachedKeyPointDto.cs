namespace Exploration.Application.TourExecutions;

// A key point the session has reached. Only a reached key point carries its secret, its image and
// its details to the client. The secret is the key point's story, so it is null while the story is
// locked by a challenge. The details are in the order of the key point, so a detail's number is its
// place in the list, starting from 1.
public sealed record ReachedKeyPointDto(
    Guid Id,
    string Name,
    string? Secret,
    string ImageAddress,
    List<ReachedKeyPointDetailDto> Details);
