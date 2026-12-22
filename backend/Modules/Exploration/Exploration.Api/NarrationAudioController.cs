using Exploration.Application.NarrationAudio;
using Microsoft.AspNetCore.Mvc;

namespace Exploration.Api;

// An audio element cannot send a token, so the audio is open to anyone who has its name, the same
// as a stored image: the name ends in a random Guid and the folder is never listed.
[ApiController]
[Route("api/exploration/narration-audio")]
public sealed class NarrationAudioController : ControllerBase
{
    private readonly NarrationAudioQueries _audioQueries;

    public NarrationAudioController(NarrationAudioQueries audioQueries)
    {
        _audioQueries = audioQueries;
    }

    [HttpGet("{fileName}")]
    public async Task<ActionResult> Get(string fileName)
    {
        var audio = await _audioQueries.GetAsync(fileName);
        // Range requests let the player jump to any second without loading the whole file again.
        return File(audio.Content, audio.ContentType, enableRangeProcessing: true);
    }
}
