namespace Exploration.Application.NarrationAuthoring;

// The part of the take tourists hear, in seconds from the start of its recording.
public sealed record TrimNarrationTakeDto(double StartInSeconds, double EndInSeconds);
