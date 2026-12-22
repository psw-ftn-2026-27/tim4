using Exploration.Application.KeyPointNarrations;
using Shared.Domain.Exceptions;

namespace Exploration.Application.NarrationAudio;

public sealed class NarrationAudioQueries
{
    private readonly IAudioStorage _audioStorage;

    public NarrationAudioQueries(IAudioStorage audioStorage)
    {
        _audioStorage = audioStorage;
    }

    public async Task<StoredAudio> GetAsync(string fileName)
    {
        return await _audioStorage.ReadAsync(fileName)
            ?? throw new NotFoundException($"Audio {fileName} does not exist.");
    }
}
