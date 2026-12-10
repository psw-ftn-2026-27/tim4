namespace Exploration.Application.NarrationPlayback;

// Sent once per playback, when it ends or is interrupted: the furthest second it reached.
public sealed record RecordListeningDto(Guid KeyPointId, double ListenedSeconds);
