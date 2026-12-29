using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// A place that replaces its key point when the key point is not available.
public sealed class AlternativeKeyPoint : Entity
{
    // Null until conditions are entered.
    private Availability? _availability;

    public string Name { get; private set; }
    public Location Location { get; private set; }
    public string Story { get; private set; }
    public Availability Availability => _availability ?? new Availability([], [], false);

    private AlternativeKeyPoint()
    {
        Name = null!;
        Location = null!;
        Story = null!;
    }

    internal AlternativeKeyPoint(string name, Location location, string story)
        : base(Guid.NewGuid())
    {
        Name = null!;
        Location = null!;
        Story = null!;
        ChangeTo(name, location, story);
    }

    internal void ChangeTo(string name, Location location, string story)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Alternativa mora da ima naziv.");
        }
        if (location is null)
        {
            throw new DomainException("Alternativa mora da ima lokaciju.");
        }
        if (string.IsNullOrWhiteSpace(story))
        {
            throw new DomainException("Alternativa mora da ima priču.");
        }

        Name = name;
        Location = location;
        Story = story;
    }

    // The same alternative, with the same ID, as a new object. Its values are copied too, because EF
    // Core does not let two objects own the same value.
    internal AlternativeKeyPoint Copy() => new()
    {
        Id = Id,
        Name = Name,
        Location = Location with { },
        Story = Story,
        _availability = _availability?.Copy()
    };

    internal void ChangeAvailability(Availability availability)
    {
        _availability = availability;
    }
}
