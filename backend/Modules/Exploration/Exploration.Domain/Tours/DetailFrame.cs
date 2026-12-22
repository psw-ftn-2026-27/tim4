using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// The position and size of a detail's frame, in percent of the image's width (Left, Width) and
// height (Top, Height), so the frame stays in place however large the image is shown.
public sealed record DetailFrame
{
    public double Left { get; private init; }
    public double Top { get; private init; }
    public double Width { get; private init; }
    public double Height { get; private init; }

    private DetailFrame() { }

    public DetailFrame(double left, double top, double width, double height)
    {
        if (!double.IsFinite(left) || !double.IsFinite(top) || !double.IsFinite(width) || !double.IsFinite(height))
        {
            throw new DomainException("A detail frame must be given in finite numbers.");
        }
        if (width <= 0 || height <= 0)
        {
            throw new DomainException("A detail frame must have a width and a height greater than 0.");
        }
        if (left < 0 || top < 0 || left + width > 100 || top + height > 100)
        {
            throw new DomainException("A detail frame must lie entirely inside the image.");
        }

        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }
}
