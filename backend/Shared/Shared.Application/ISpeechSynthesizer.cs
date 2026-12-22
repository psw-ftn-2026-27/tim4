namespace Shared.Application;

// Turns text into an audio file on the server. Declared here and implemented in
// Shared.Infrastructure, so a module never depends on the speech service.
public interface ISpeechSynthesizer
{
    // voiceCode is the Code of a SpeechVoice; speed is between SpeechVoice.MinimumSpeed and
    // MaximumSpeed, where 1 is the voice's normal speed. The module checks both in its domain
    // before it calls this.
    Task<SynthesizedSpeech> SynthesizeAsync(string text, string voiceCode, double speed);
}

// The audio is MP3 from the speech service, or WAV silence when no key is set (local work, tests).
public sealed record SynthesizedSpeech(byte[] Content, double DurationInSeconds);
