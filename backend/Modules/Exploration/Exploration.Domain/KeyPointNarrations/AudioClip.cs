using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// The stored audio of a take: where it is kept and how long it plays.
public sealed record AudioClip
{
    public const double MaximumDurationInSeconds = 120;

    public string Address { get; private init; }
    public double DurationInSeconds { get; private init; }

    private AudioClip()
    {
        Address = null!;
    }

    public AudioClip(string address, double durationInSeconds)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new DomainException("Zvučni zapis mora imati adresu.");
        }
        if (!double.IsFinite(durationInSeconds) || durationInSeconds <= 0)
        {
            throw new DomainException("Zvučni zapis mora trajati duže od 0 sekundi.");
        }
        if (durationInSeconds > MaximumDurationInSeconds)
        {
            throw new DomainException($"Zvučni zapis može trajati najviše {MaximumDurationInSeconds} sekundi.");
        }

        Address = address;
        DurationInSeconds = durationInSeconds;
    }
}
