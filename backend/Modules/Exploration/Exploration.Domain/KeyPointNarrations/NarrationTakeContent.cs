namespace Exploration.Domain.KeyPointNarrations;

// What the author brings to a new take: how the audio was made, the audio and the text it speaks.
// The take checks that these fit together when it is made.
public sealed record NarrationTakeContent(
    NarrationSource Source,
    AudioClip Audio,
    Transcript Transcript,
    // Only a generated take has them.
    VoiceSettings? Voice);
