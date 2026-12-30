using Games.Application.DistrictAuthoring;
using Games.Application.DistrictParticipants;
using Games.Application.Districts;
using Games.Domain.Districts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.DistrictBrowsing;

public sealed class DistrictBrowsingQueries
{
    private readonly IDistrictReadRepository _map;
    private readonly IDistrictRepository _districts;
    private readonly DistrictChallengeCatalog _catalog;
    private readonly IDistrictParticipantReadRepository _participants;

    public DistrictBrowsingQueries(IDistrictReadRepository map, IDistrictRepository districts,
        DistrictChallengeCatalog catalog, IDistrictParticipantReadRepository participants)
    {
        _map = map;
        _districts = districts;
        _catalog = catalog;
        _participants = participants;
    }

    public async Task<DistrictMapDto> GetMapAsync(Guid playerId, DateOnly? day)
    {
        var today = DistrictCalendar.Day(DateTime.UtcNow);
        var tomorrow = today.AddDays(1);
        var before = day is DateOnly selected && selected < today
            ? DistrictCalendar.StartOfDay(selected.AddDays(1))
            : (DateTime?)null;

        var districts = await _map.GetMapAsync(before);
        var firstChange = await _map.GetFirstOwnershipChangeAsync();
        var historyDays = firstChange is DateTime first ? today.DayNumber - DistrictCalendar.Day(first).DayNumber + 1 : 0;
        var playerIds = districts.Select(item => item.OwnerId).OfType<Guid>().Append(playerId).Distinct().ToList();
        var names = await _participants.GetNicknamesAsync(playerIds);
        return new DistrictMapDto(today, historyDays, names.GetValueOrDefault(playerId), districts.Select(item => item with
        {
            OwnerName = item.OwnerId is Guid id ? names.GetValueOrDefault(id) ?? "Istraživač" : null,
            Status = item.OwnerId switch
            {
                null => "unowned",
                var owner when owner != playerId => "other",
                _ when before is null && item.DefenseDueAtUtc is DateTime due && DistrictCalendar.Day(due) <= tomorrow
                    => "atRisk",
                _ => "owned"
            }
        }).ToList());
    }

    public async Task<DistrictDetailsDto> GetDetailsAsync(Guid id, Guid playerId, bool weekly, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Clamp(page, 1, int.MaxValue / pageSize);
        var district = await _districts.GetByIdAsync(id)
            ?? throw new NotFoundException("Kvart ne postoji.");
        var now = DateTime.UtcNow;
        var weekStart = DistrictCalendar.StartOfDay(DistrictCalendar.StartOfWeek(DistrictCalendar.Day(now)));
        var overall = DistrictStandings.Rank(district.Completions, district.OwnerId);
        var week = DistrictStandings.Rank(district.Completions.Where(item => item.CompletedAtUtc >= weekStart));
        var standings = weekly ? week : overall;
        var offset = (page - 1) * pageSize;
        var visible = standings.Skip(offset).Take(pageSize).ToList();

        var ids = visible.Select(entry => entry.PlayerId).ToHashSet();
        if (district.OwnerId is Guid ownerId)
        {
            ids.Add(ownerId);
        }
        var names = await _participants.GetNicknamesAsync(ids.ToList());
        var ranking = visible.Select((entry, index) => new DistrictRankingDto(
            offset + index + 1, names.GetValueOrDefault(entry.PlayerId), entry.Score,
            entry.ReachedAtUtc, entry.PlayerId == playerId)).ToList();

        var published = (await _catalog.GetPublishedAsync()).ToDictionary(challenge => challenge.Id);
        var solved = district.Completions.Where(item => item.PlayerId == playerId)
            .Select(item => item.ChallengeId).ToHashSet();
        var challenges = district.Challenges.Select(item =>
        {
            var entry = published.GetValueOrDefault(item.ChallengeId);
            return new DistrictChallengeProgressDto(item.ChallengeId, entry?.Name ?? "Nedostupan izazov",
                entry?.Kind, solved.Contains(item.ChallengeId));
        }).OrderBy(item => item.Name).ToList();

        return new DistrictDetailsDto(id, district.Name, district.Description,
            district.OwnerId is Guid leader ? names.GetValueOrDefault(leader) ?? "Istraživač" : null,
            challenges, DistrictStatistics.Calculate(district, playerId, now, overall),
            DistrictStatistics.FindRank(overall, playerId), DistrictStatistics.FindRank(week, playerId),
            new PageResult<DistrictRankingDto>(ranking, standings.Count));
    }
}
