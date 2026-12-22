namespace Exploration.Application.NarrationPlayback;

// The active take of a key point's story; the transcript is there for when listening is not possible.
// The duration is the part tourists hear; the trim, when set, says where that part lies in the recording.
public sealed record PlayableNarrationDto(
    string AudioFileName,
    double DurationInSeconds,
    double? TrimStartInSeconds,
    double? TrimEndInSeconds,
    string Transcript);
