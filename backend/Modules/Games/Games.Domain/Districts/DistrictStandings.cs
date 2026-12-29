namespace Games.Domain.Districts;

public sealed record DistrictStanding(Guid PlayerId, int Score, DateTime ReachedAtUtc);

public static class DistrictStandings
{
    public static List<DistrictStanding> Rank(IEnumerable<DistrictCompletion> completions, Guid? ownerId = null) =>
        completions.GroupBy(item => item.PlayerId)
            .Select(player => new DistrictStanding(player.Key, player.Count(), player.Max(item => item.CompletedAtUtc)))
            .OrderByDescending(player => player.Score)
            .ThenBy(player => player.ReachedAtUtc)
            .ThenBy(player => player.PlayerId != ownerId)
            .ThenBy(player => player.PlayerId)
            .ToList();
}
