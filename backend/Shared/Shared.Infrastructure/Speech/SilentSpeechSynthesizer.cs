using System.Text;
using Shared.Application;
using Shared.Domain.Speech;

namespace Shared.Infrastructure.Speech;

// Stands in for the speech service when no key is set: local work without an account, CI and
// integration tests. It returns WAV silence about as long as the text would take to say, so the
// whole flow (storing, playing, analytics) works without the service.
internal sealed class SilentSpeechSynthesizer : ISpeechSynthesizer
{
    private const int SampleRate = 8000;
    private const double WordsPerSecond = 2.5;
    // 8-bit PCM is unsigned, so silence is the middle value.
    private const byte Silence = 0x80;
    private const int HeaderSize = 44;

    public Task<SynthesizedSpeech> SynthesizeAsync(string text, string voiceCode, double speed)
    {
        if (!SpeechVoice.IsKnown(voiceCode))
        {
            throw new ArgumentOutOfRangeException(nameof(voiceCode), voiceCode, "Unknown speech voice.");
        }

        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        var seconds = Math.Max(1, words / WordsPerSecond / speed);
        var samples = (int)(seconds * SampleRate);

        var content = new byte[HeaderSize + samples];
        using (var writer = new BinaryWriter(new MemoryStream(content)))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(HeaderSize - 8 + samples);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(SampleRate);
            writer.Write(SampleRate);
            writer.Write((short)1);
            writer.Write((short)8);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples);
        }
        Array.Fill(content, Silence, HeaderSize, samples);

        return Task.FromResult(new SynthesizedSpeech(content, (double)samples / SampleRate));
    }
}
