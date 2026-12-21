namespace Exploration.Application.TourExecutions;

// A detail of a reached key point. The frame is in percent of the image, as the author marked it.
// Story is null until the tourist finds the detail in this session.
public sealed record ReachedKeyPointDetailDto(
    Guid Id,
    string Name,
    double Left,
    double Top,
    double Width,
    double Height,
    bool IsFound,
    string? Story);
