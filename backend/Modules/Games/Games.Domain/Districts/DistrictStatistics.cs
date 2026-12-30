namespace Games.Domain.Districts;

public sealed record DistrictStatistics(int Participants, int LeadingScore, int TiedAtTop, int BehindLeader,
    int? RankChange, int OwnershipChanges)
{
    public static DistrictStatistics Calculate(District district, Guid playerId, DateTime nowUtc,
        IReadOnlyList<DistrictStanding> standings)
    {
        var previousDayEnd = DistrictCalendar.StartOfDay(DistrictCalendar.Day(nowUtc));
        var previous = DistrictStandings.Rank(district.Completions.Where(item => item.CompletedAtUtc < previousDayEnd));
        var rank = FindRank(standings, playerId);
        var previousRank = FindRank(previous, playerId);
        var leadingScore = standings.FirstOrDefault()?.Score ?? 0;
        return new DistrictStatistics(
            standings.Count,
            leadingScore,
            standings.Count(entry => entry.Score == leadingScore),
            leadingScore - (standings.FirstOrDefault(entry => entry.PlayerId == playerId)?.Score ?? 0),
            previousRank - rank,
            district.OwnershipChanges.Count(change => change.ChangedAtUtc >= nowUtc.AddDays(-7)));
    }

    public static int? FindRank(IReadOnlyList<DistrictStanding> standings, Guid playerId)
    {
        for (var index = 0; index < standings.Count; index++)
        {
            if (standings[index].PlayerId == playerId)
            {
                return index + 1;
            }
        }

        return null;
    }
}
