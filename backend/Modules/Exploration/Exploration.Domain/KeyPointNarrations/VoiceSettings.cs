using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// The voice and speed a generated take was spoken with, kept so the author can generate it again.
public sealed record VoiceSettings
{
    public const double MinimumSpeed = 0.5;
    public const double MaximumSpeed = 2;

    public string Voice { get; private init; }
    public double Speed { get; private init; }

    private VoiceSettings()
    {
        Voice = null!;
    }

    public VoiceSettings(string voice, double speed)
    {
        if (string.IsNullOrWhiteSpace(voice))
        {
            throw new DomainException("Generisana priča mora imati izabran glas.");
        }
        if (!double.IsFinite(speed) || speed < MinimumSpeed || speed > MaximumSpeed)
        {
            throw new DomainException($"Brzina govora mora biti između {MinimumSpeed} i {MaximumSpeed}.");
        }

        Voice = voice;
        Speed = speed;
    }
}
