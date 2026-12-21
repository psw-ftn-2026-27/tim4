namespace Exploration.Application.TourExecutions;

// A detail of a key point as the queries read it, story included. It never leaves the application
// layer: the queries pass the story on only for a detail the session has found.
public sealed record ExecutedDetailDto(
    Guid Id,
    string Name,
    string Story,
    double Left,
    double Top,
    double Width,
    double Height);
