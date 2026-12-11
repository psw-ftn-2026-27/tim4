using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// The overview of what a tourist found needs all their sessions and the tours of those sessions:
// the sessions know what was reached and found, the tours know which details their key points have.
// So the rules of the overview live here and not in one of the two aggregates.
public sealed class DetailFindingOverview
{
    public FindingSummary Summarize(IReadOnlyList<TourExecution> executions, IReadOnlyList<Tour> tours)
    {
        var counted = CountedTours(executions, tours);

        var foundCount = counted.Sum(tour => tour.Found.Count);
        var detailCount = counted.Sum(tour => tour.Details.Count);
        var tourFindings = counted
            .Select(tour => new TourFinding(
                tour.Tour.Id,
                tour.Tour.Name,
                tour.Execution.Id,
                tour.Found.Count,
                tour.Details.Count,
                Percent(tour.Found.Count, tour.Details.Count)))
            .ToList();

        return new FindingSummary(
            counted.Count,
            foundCount,
            detailCount,
            Percent(foundCount, detailCount),
            tourFindings,
            AverageMinutesToFind(counted),
            MostMissed(counted),
            Last(counted));
    }

    // P1, P2 and P4: for each tour, the latest session that was not abandoned; in it, only the details
    // of reached key points; a tour without such details is left out. The latest sessions come first.
    private static List<CountedTour> CountedTours(IReadOnlyList<TourExecution> executions, IReadOnlyList<Tour> tours)
    {
        var counted = new List<CountedTour>();
        var latestExecutions = executions
            .Where(execution => execution.Status != TourExecutionStatus.Abandoned)
            .GroupBy(execution => execution.TourId)
            .Select(group => group.MaxBy(execution => execution.StartedAt)!)
            .OrderByDescending(execution => execution.StartedAt);

        foreach (var execution in latestExecutions)
        {
            var tour = tours.SingleOrDefault(tour => tour.Id == execution.TourId);
            if (tour is null)
            {
                continue;
            }

            var details = tour.KeyPoints
                .Where(keyPoint => execution.HasReached(keyPoint.Id))
                .SelectMany(keyPoint => keyPoint.Details)
                .ToList();
            if (details.Count == 0)
            {
                continue;
            }

            var found = execution.FoundDetails
                .Where(foundDetail => details.Any(detail => detail.Id == foundDetail.DetailId))
                .ToList();
            counted.Add(new CountedTour(execution, tour, details, found));
        }

        return counted;
    }

    // From reaching a key point to finding one of its details, over every counted find.
    private static int? AverageMinutesToFind(List<CountedTour> counted)
    {
        var minutes = counted
            .SelectMany(tour => tour.Found.Select(found =>
                (found.FoundAt - ReachedAt(tour.Execution, found.KeyPointId)).TotalMinutes))
            .ToList();

        return minutes.Count == 0 ? null : (int)Math.Round(minutes.Average(), MidpointRounding.AwayFromZero);
    }

    // Only completed sessions; with the same number missed, the later completed one wins.
    private static MostMissedTour? MostMissed(List<CountedTour> counted)
    {
        var mostMissed = counted
            .Where(tour => tour.Execution.Status == TourExecutionStatus.Completed)
            .Where(tour => tour.Missed > 0)
            .OrderByDescending(tour => tour.Missed)
            .ThenByDescending(tour => tour.Execution.CompletedAt)
            .FirstOrDefault();

        return mostMissed is null
            ? null
            : new MostMissedTour(mostMissed.Tour.Id, mostMissed.Tour.Name, mostMissed.Execution.Id, mostMissed.Missed);
    }

    private static LastFind? Last(List<CountedTour> counted)
    {
        var finds = counted
            .SelectMany(tour => tour.Found.Select(found => (Tour: tour, Found: found)))
            .ToList();
        if (finds.Count == 0)
        {
            return null;
        }

        var last = finds.MaxBy(find => find.Found.FoundAt);
        var detail = last.Tour.Details.Single(detail => detail.Id == last.Found.DetailId);
        return new LastFind(detail.Name, last.Tour.Tour.Name, last.Found.FoundAt);
    }

    private static DateTime ReachedAt(TourExecution execution, Guid keyPointId) =>
        execution.ReachedKeyPoints.Single(reached => reached.KeyPointId == keyPointId).ReachedAt;

    private static int Percent(int part, int whole) =>
        whole == 0 ? 0 : (int)Math.Round(part * 100.0 / whole, MidpointRounding.AwayFromZero);

    // A tour as the overview counts it: its counted session, the details of the reached key points,
    // and the finds among them.
    private sealed record CountedTour(TourExecution Execution, Tour Tour, List<KeyPointDetail> Details,
        List<FoundDetail> Found)
    {
        public int Missed => Details.Count - Found.Count;
    }
}
