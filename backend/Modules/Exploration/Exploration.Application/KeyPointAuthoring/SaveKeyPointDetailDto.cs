namespace Exploration.Application.KeyPointAuthoring;

// The frame is given in percent of the image's width (Left, Width) and height (Top, Height).
public sealed record SaveKeyPointDetailDto(
    string Name,
    string Story,
    double Left,
    double Top,
    double Width,
    double Height);
