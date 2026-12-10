using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// An audio file an author sends for a take, recognized by the signature at its start rather than
// by its name, which the client chooses. It is never stored itself; the storage keeps its bytes
// and the take keeps the address it gets.
public sealed class AudioFile
{
    // The host refuses a request slightly larger than this.
    public const int MaximumSizeInBytes = 5 * 1024 * 1024;

    public byte[] Content { get; }
    public string ContentType { get; }
    public string Extension { get; }

    public AudioFile(byte[] content)
    {
        if (content is null || content.Length == 0)
        {
            throw new DomainException("Verzija priče mora imati zvučni zapis.");
        }
        if (content.Length > MaximumSizeInBytes)
        {
            throw new DomainException("Zvučni zapis može biti najviše 5 MB.");
        }

        (ContentType, Extension) = Recognize(content)
            ?? throw new DomainException("Zvučni zapis mora biti u formatu WebM, Ogg, MP3, WAV ili M4A.");
        Content = content;
    }

    private static (string ContentType, string Extension)? Recognize(byte[] content)
    {
        if (StartsWith(content, 0, 0x1A, 0x45, 0xDF, 0xA3))
        {
            return ("audio/webm", ".webm");
        }
        if (StartsWith(content, 0, (byte)'O', (byte)'g', (byte)'g', (byte)'S'))
        {
            return ("audio/ogg", ".ogg");
        }
        if (StartsWith(content, 0, (byte)'I', (byte)'D', (byte)'3')
            || (content.Length > 1 && content[0] == 0xFF && (content[1] & 0xE0) == 0xE0))
        {
            return ("audio/mpeg", ".mp3");
        }
        if (StartsWith(content, 0, (byte)'R', (byte)'I', (byte)'F', (byte)'F')
            && StartsWith(content, 8, (byte)'W', (byte)'A', (byte)'V', (byte)'E'))
        {
            return ("audio/wav", ".wav");
        }
        // Safari records in the MP4 container, which names itself four bytes in.
        if (StartsWith(content, 4, (byte)'f', (byte)'t', (byte)'y', (byte)'p'))
        {
            return ("audio/mp4", ".m4a");
        }
        return null;
    }

    private static bool StartsWith(byte[] content, int offset, params byte[] signature) =>
        content.Length >= offset + signature.Length
        && content.AsSpan(offset, signature.Length).SequenceEqual(signature);
}
