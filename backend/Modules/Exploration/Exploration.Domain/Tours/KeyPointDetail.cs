using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

public sealed class KeyPointDetail : Entity
{
    public string Name { get; private set; }
    public string Story { get; private set; }
    public DetailFrame Frame { get; private set; }

    private KeyPointDetail()
    {
        Name = null!;
        Story = null!;
        Frame = null!;
    }

    internal KeyPointDetail(string name, string story, DetailFrame frame)
        : base(Guid.NewGuid())
    {
        Name = null!;
        Story = null!;
        Frame = null!;
        ChangeTo(name, story, frame);
    }

    internal void ChangeTo(string name, string story, DetailFrame frame)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A detail requires a name.");
        }
        if (string.IsNullOrWhiteSpace(story))
        {
            throw new DomainException("A detail requires a story.");
        }
        if (frame is null)
        {
            throw new DomainException("A detail requires a frame.");
        }

        Name = name;
        Story = story;
        Frame = frame;
    }
}
