using Exploration.Application.Tours;

namespace Exploration.Application.TourExecutions;

// A key point as the queries read it, secret and stories included. It never leaves the application
// layer: the queries pass the secret on only for a key point the session has reached and whose story
// is not locked by a challenge, and a story only for a detail the session has found. Challenge is the
// bound challenge without its name, which only Games knows. A key point replaced by an alternative takes
// the alternative's name, location, and story, and has no image and no details.
public sealed record ExecutedKeyPointDto(
    Guid Id,
    string Name,
    double Latitude,
    double Longitude,
    string? Secret,
    string? ImageAddress,
    List<ExecutedDetailDto> Details,
    KeyPointChallengeDto? Challenge,
    List<ExecutedAlternativeDto> Alternatives);
