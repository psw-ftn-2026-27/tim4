using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// The tourist's listening to the story of one key point in a session, over every playback of it.
public sealed record ListenedNarration
{
    // Listening is complete once a playback reaches this share of the take's length.
    public const double CompletionShare = 0.9;

    public Guid KeyPointId { get; private init; }
    // The take that was heard; it cannot change once the tour is published.
    public Guid TakeId { get; private init; }
    public double DurationInSeconds { get; private init; }
    // The furthest second any playback reached.
    public double ListenedSeconds { get; private init; }
    public bool IsCompleted { get; private init; }
    // Every playback after the first one.
    public int ReplayCount { get; private init; }

    private ListenedNarration() { }

    public ListenedNarration(Guid keyPointId, Guid takeId, double durationInSeconds, double listenedSeconds)
    {
        EnsureWithinTake(durationInSeconds, listenedSeconds);

        KeyPointId = keyPointId;
        TakeId = takeId;
        DurationInSeconds = durationInSeconds;
        ListenedSeconds = listenedSeconds;
        IsCompleted = listenedSeconds >= durationInSeconds * CompletionShare;
    }

    internal ListenedNarration Replayed(double listenedSeconds)
    {
        EnsureWithinTake(DurationInSeconds, listenedSeconds);

        var furthest = Math.Max(ListenedSeconds, listenedSeconds);
        return this with
        {
            ListenedSeconds = furthest,
            IsCompleted = furthest >= DurationInSeconds * CompletionShare,
            ReplayCount = ReplayCount + 1
        };
    }

    private static void EnsureWithinTake(double durationInSeconds, double listenedSeconds)
    {
        if (!double.IsFinite(listenedSeconds) || listenedSeconds < 0)
        {
            throw new DomainException("Preslušano vreme mora biti broj sekundi veći ili jednak 0.");
        }
        if (listenedSeconds > durationInSeconds)
        {
            throw new DomainException("Preslušano vreme ne može biti duže od trajanja priče.");
        }
    }
}
