using Games.Domain.Districts;
using Shared.Domain;

namespace Games.Application.DistrictBrowsing;

public sealed record DistrictDetailsDto(Guid Id, string Name, string Description, string? OwnerName,
    List<DistrictChallengeProgressDto> Challenges, DistrictStatistics Statistics,
    int? OverallRank, int? WeeklyRank, PageResult<DistrictRankingDto> Ranking);

public sealed record DistrictChallengeProgressDto(Guid Id, string Name, string? Kind, bool Solved);
public sealed record DistrictRankingDto(int Rank, string? Name, int Score, DateTime ReachedAtUtc, bool IsCurrentPlayer);
