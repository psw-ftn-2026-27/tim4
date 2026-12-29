namespace Games.Application.DistrictAuthoring;

public sealed record DistrictContentDto(string Name, string Description, List<DistrictPointDto>? Boundary,
    List<Guid>? ChallengeIds);

public sealed record DistrictPointDto(double? Latitude, double? Longitude);
