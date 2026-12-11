namespace Exploration.Application.NarrationPlayback;

// The active take of a key point's story; the transcript is there for when listening is not possible.
public sealed record PlayableNarrationDto(string AudioFileName, double DurationInSeconds, string Transcript);
