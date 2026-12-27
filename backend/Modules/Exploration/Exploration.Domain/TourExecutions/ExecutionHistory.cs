using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// The history needs all of a tourist's sessions and the tours of those sessions: the sessions know what
// was reached and walked, the tours know their key points and tags. So its rules live here and not in
// one of the two aggregates.
public sealed class ExecutionHistory
{
    private const int FavoriteTagCount = 3;

    public ExecutionHistorySummary Summarize(IReadOnlyList<TourExecution> executions, IReadOnlyList<Tour> tours,
        DateTime now)
    {
        var completed = executions.Where(execution => execution.Status == TourExecutionStatus.Completed).ToList();
        var abandonedCount = executions.Count(execution => execution.Status == TourExecutionStatus.Abandoned);

        return new ExecutionHistorySummary(
            PastExecutions(executions, tours, now),
            completed.Count,
            abandonedCount,
            // A session in progress is not finished yet, so it counts neither for nor against completion.
            Percent(completed.Count, completed.Count + abandonedCount),
            executions.Sum(execution => execution.WalkedDistanceInKm()),
            completed.Count == 0 ? null : Round(completed.Average(execution => execution.Duration(now).TotalMinutes)),
            FavoriteTags(completed, tours));
    }

    private static List<PastExecution> PastExecutions(IReadOnlyList<TourExecution> executions,
        IReadOnlyList<Tour> tours, DateTime now)
    {
        var pastExecutions = new List<PastExecution>();
        foreach (var execution in executions.OrderByDescending(execution => execution.StartedAt))
        {
            var tour = tours.SingleOrDefault(tour => tour.Id == execution.TourId);
            if (tour is null)
            {
                continue;
            }

            pastExecutions.Add(new PastExecution(
                execution.Id,
                tour.Id,
                tour.Name,
                execution.Status,
                execution.StartedAt,
                Round(execution.Duration(now).TotalMinutes),
                Percent(execution.ReachedKeyPointCount, tour.KeyPoints.Count),
                execution.WalkedDistanceInKm()));
        }
        return pastExecutions;
    }

    // The tags found on the most completed tours; a tour completed several times counts once, and tags
    // on equally many tours are in alphabetical order.
    private static List<string> FavoriteTags(List<TourExecution> completed, IReadOnlyList<Tour> tours)
    {
        return tours
            .Where(tour => completed.Any(execution => execution.TourId == tour.Id))
            .SelectMany(tour => tour.Tags.Distinct())
            .GroupBy(tag => tag)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .Take(FavoriteTagCount)
            .Select(group => group.Key)
            .ToList();
    }

    private static int Percent(int part, int whole) => whole == 0 ? 0 : Round(part * 100.0 / whole);

    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
