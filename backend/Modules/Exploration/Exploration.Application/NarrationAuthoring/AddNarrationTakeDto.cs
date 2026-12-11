namespace Exploration.Application.NarrationAuthoring;

// The audio itself arrives beside this as a file. A generated take is made from text on the
// server, so a sent file is either recorded in the studio or uploaded.
public sealed record AddNarrationTakeDto(bool IsRecorded, double DurationInSeconds, string Transcript);
