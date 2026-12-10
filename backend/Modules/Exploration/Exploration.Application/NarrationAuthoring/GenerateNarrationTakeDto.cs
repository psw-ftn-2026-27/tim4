namespace Exploration.Application.NarrationAuthoring;

// A take spoken from text on the server: no file is sent. Voice is the code of a platform voice.
public sealed record GenerateNarrationTakeDto(string Transcript, string Voice, double Speed);
