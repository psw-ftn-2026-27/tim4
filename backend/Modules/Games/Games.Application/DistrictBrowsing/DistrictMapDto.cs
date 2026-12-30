using Games.Application.DistrictAuthoring;

namespace Games.Application.DistrictBrowsing;

public sealed record DistrictMapDto(DateOnly Today, int HistoryDays, string? MyNickname, List<DistrictMapItemDto> Districts);

public sealed record DistrictMapItemDto(Guid Id, string Name, List<DistrictPointDto> Boundary,
    Guid? OwnerId, DateTime? DefenseDueAtUtc, string Status = "unowned", string? OwnerName = null);
