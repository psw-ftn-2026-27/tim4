using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// The author's view of how tourists listen to the stories of a tour. It needs the tour, its stories
// and every session of it, so it lives here and not in one of the three aggregates.
public sealed class ListeningAnalytics
{
    public const int HeatmapParts = 20;

    public TourListeningStats Analyze(Tour tour, IReadOnlyList<KeyPointNarration> narrations,
        IReadOnlyList<TourExecution> executions)
    {
        // An archived tour was published and its buyers still walk it.
        if (tour.Status != TourStatus.Published && tour.Status != TourStatus.Archived)
        {
            throw new DomainException("Analitika slušanja postoji samo za objavljenu turu.");
        }

        var stories = tour.KeyPoints
            .Select(keyPoint => narrations.SingleOrDefault(narration =>
                narration.TourId == tour.Id && narration.KeyPointId == keyPoint.Id))
            .OfType<KeyPointNarration>()
            .Where(narration => narration.ActiveTake is not null)
            .ToList();
        var sessions = executions.Where(execution => execution.TourId == tour.Id).ToList();

        var keyPoints = stories.Select(story => AnalyzeKeyPoint(story.KeyPointId, sessions)).ToList();
        // MinBy keeps the first of equal rates, which is the earliest key point in tour order.
        var weakest = keyPoints.Where(stats => stats.CompletionRate is not null).MinBy(stats => stats.CompletionRate);

        var listenedWithSource = sessions
            .SelectMany(session => session.ListenedNarrations)
            .Select(listened => (Listened: listened, Source: SourceOf(listened, stories)))
            .Where(pair => pair.Source is not null)
            .ToList();
        var authorVoice = listenedWithSource
            .Where(pair => pair.Source != NarrationSource.Generated)
            .Select(pair => pair.Listened)
            .ToList();
        var generated = listenedWithSource
            .Where(pair => pair.Source == NarrationSource.Generated)
            .Select(pair => pair.Listened)
            .ToList();

        return new TourListeningStats(keyPoints, CompletionRate(authorVoice), CompletionRate(generated), weakest?.KeyPointId);
    }

    private static KeyPointListeningStats AnalyzeKeyPoint(Guid keyPointId, List<TourExecution> sessions)
    {
        var listenings = sessions
            .Select(session => session.GetListening(keyPointId))
            .OfType<ListenedNarration>()
            .ToList();
        var interrupted = listenings.Where(listened => !listened.IsCompleted).ToList();

        var heatmap = new int[HeatmapParts];
        foreach (var listened in interrupted)
        {
            var part = (int)(listened.ListenedSeconds / listened.DurationInSeconds * HeatmapParts);
            heatmap[Math.Min(part, HeatmapParts - 1)]++;
        }

        return new KeyPointListeningStats(
            keyPointId,
            sessions.Count(session => session.HasReached(keyPointId)),
            listenings.Sum(listened => 1 + listened.ReplayCount),
            CompletionRate(listenings),
            listenings.Count == 0 ? null : listenings.Average(listened => listened.ListenedSeconds / listened.DurationInSeconds),
            interrupted.Count == 0 ? null : interrupted.Average(listened => listened.ListenedSeconds),
            listenings.Sum(listened => listened.ReplayCount),
            heatmap);
    }

    private static double? CompletionRate(List<ListenedNarration> listenings) =>
        listenings.Count == 0 ? null : (double)listenings.Count(listened => listened.IsCompleted) / listenings.Count;

    // Null for a take that is no longer in the story, which cannot happen once the tour is published.
    private static NarrationSource? SourceOf(ListenedNarration listened, List<KeyPointNarration> stories) =>
        stories
            .Where(story => story.KeyPointId == listened.KeyPointId)
            .SelectMany(story => story.Takes)
            .SingleOrDefault(take => take.Id == listened.TakeId)
            ?.Source;
}
