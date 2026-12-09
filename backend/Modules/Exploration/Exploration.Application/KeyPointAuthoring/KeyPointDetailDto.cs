namespace Exploration.Application.KeyPointAuthoring;

public sealed record KeyPointDetailDto(
    Guid Id,
    string Name,
    string Story,
    double Left,
    double Top,
    double Width,
    double Height);
