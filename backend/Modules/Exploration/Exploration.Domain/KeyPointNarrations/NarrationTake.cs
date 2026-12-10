using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// One version of a key point's story. The author can keep several and choose which one tourists hear.
public sealed class NarrationTake : Entity
{
    public NarrationSource Source { get; private set; }
    public AudioClip Audio { get; private set; }
    public Transcript Transcript { get; private set; }
    // Only a generated take has them.
    public VoiceSettings? Voice { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private NarrationTake()
    {
        Audio = null!;
        Transcript = null!;
    }

    internal NarrationTake(NarrationSource source, AudioClip audio, Transcript transcript, VoiceSettings? voice,
        DateTime now)
        : base(Guid.NewGuid())
    {
        if (audio is null)
        {
            throw new DomainException("Verzija priče mora imati zvučni zapis.");
        }
        if (transcript is null)
        {
            throw new DomainException("Verzija priče mora imati tekst.");
        }
        if (source == NarrationSource.Generated && voice is null)
        {
            throw new DomainException("Generisana priča mora imati podešavanja glasa.");
        }
        if (source != NarrationSource.Generated && voice is not null)
        {
            throw new DomainException("Podešavanja glasa ima samo generisana priča.");
        }

        Source = source;
        Audio = audio;
        Transcript = transcript;
        Voice = voice;
        CreatedAt = now;
    }
}
