using Exploration.Application.KeyPointNarrations;
using Exploration.Domain.KeyPointNarrations;

namespace Exploration.Infrastructure.Audio;

// Keeps the audio of stories in one folder, under a random name, the same way the platform keeps
// images. The folder is served through the module's own endpoint, not as static files.
internal sealed class DiskAudioStorage : IAudioStorage
{
    private static readonly Dictionary<string, string> ContentTypes = new()
    {
        [".webm"] = "audio/webm",
        [".ogg"] = "audio/ogg",
        [".mp3"] = "audio/mpeg",
        [".wav"] = "audio/wav",
        [".m4a"] = "audio/mp4"
    };

    private readonly string _folder;

    public DiskAudioStorage(string folder)
    {
        _folder = folder;
        Directory.CreateDirectory(_folder);
    }

    public async Task<string> SaveAsync(AudioFile audio)
    {
        var name = $"{Guid.NewGuid()}{audio.Extension}";
        await File.WriteAllBytesAsync(Path.Combine(_folder, name), audio.Content);
        return name;
    }

    public async Task<StoredAudio?> ReadAsync(string fileName)
    {
        // Only the file name is kept, so a name can never point outside the folder.
        var name = Path.GetFileName(fileName);
        var path = Path.Combine(_folder, name);
        if (!ContentTypes.TryGetValue(Path.GetExtension(name), out var contentType) || !File.Exists(path))
        {
            return null;
        }

        return new StoredAudio(await File.ReadAllBytesAsync(path), contentType);
    }

    public Task DeleteAsync(string fileName)
    {
        // File.Delete does nothing when the file does not exist.
        File.Delete(Path.Combine(_folder, Path.GetFileName(fileName)));
        return Task.CompletedTask;
    }
}
