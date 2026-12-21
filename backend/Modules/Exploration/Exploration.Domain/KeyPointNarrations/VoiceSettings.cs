using Shared.Domain.Exceptions;
using Shared.Domain.Speech;

namespace Exploration.Domain.KeyPointNarrations;

// The voice and speed a generated take was spoken with, kept so the author can generate it again.
// The voices and the speed range are the platform's, from SpeechVoice, so the synthesizer accepts
// every value stored here.
public sealed record VoiceSettings
{
    // The Code of a SpeechVoice, never the name of a voice of the speech service.
    public string Voice { get; private init; }
    public double Speed { get; private init; }

    private VoiceSettings()
    {
        Voice = null!;
    }

    public VoiceSettings(string voice, double speed)
    {
        if (!SpeechVoice.IsKnown(voice))
        {
            throw new DomainException("Izabrani glas ne postoji.");
        }
        if (!double.IsFinite(speed) || speed < SpeechVoice.MinimumSpeed || speed > SpeechVoice.MaximumSpeed)
        {
            throw new DomainException($"Brzina govora mora biti između {SpeechVoice.MinimumSpeed} i {SpeechVoice.MaximumSpeed}.");
        }

        Voice = voice;
        Speed = speed;
    }
}
