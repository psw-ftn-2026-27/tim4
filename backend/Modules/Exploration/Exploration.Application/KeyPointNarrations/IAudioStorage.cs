using Exploration.Domain.KeyPointNarrations;

namespace Exploration.Application.KeyPointNarrations;

// The platform stores only images, so the module keeps the audio of its stories itself.
public interface IAudioStorage
{
    // Returns the name the file is kept and served under.
    Task<string> SaveAsync(AudioFile audio);

    // Null when no file is kept under that name.
    Task<StoredAudio?> ReadAsync(string fileName);

    // Deleting a name that no longer points to a file does nothing.
    Task DeleteAsync(string fileName);
}

public sealed record StoredAudio(byte[] Content, string ContentType);
