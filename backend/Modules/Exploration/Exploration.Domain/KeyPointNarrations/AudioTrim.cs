using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// The part of a take's audio that tourists hear, in seconds from the start of the recording.
// The file is never cut: the player starts at the start of the part and stops at its end.
public sealed record AudioTrim
{
    public const double MinimumLengthInSeconds = 1;

    public double StartInSeconds { get; private init; }
    public double EndInSeconds { get; private init; }

    public double LengthInSeconds => EndInSeconds - StartInSeconds;

    private AudioTrim() { }

    public AudioTrim(double startInSeconds, double endInSeconds)
    {
        if (!double.IsFinite(startInSeconds) || !double.IsFinite(endInSeconds) || startInSeconds < 0)
        {
            throw new DomainException("Početak i kraj skraćene priče moraju biti sekunde od početka snimka.");
        }
        if (endInSeconds - startInSeconds < MinimumLengthInSeconds)
        {
            throw new DomainException($"Skraćena priča mora trajati najmanje {MinimumLengthInSeconds} sekundu.");
        }

        StartInSeconds = startInSeconds;
        EndInSeconds = endInSeconds;
    }
}
