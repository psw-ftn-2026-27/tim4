using Games.Domain.TreasureHunts;

namespace Games.Application.TreasureHuntAuthoring;

public sealed record TreasureHuntDetailsDto(
    Guid Id,
    string Name,
    string Description,
    int XpReward,
    TreasureHuntStatus Status,
    HuntQuizDto Quiz,
    List<HuntLocationChallengeDto> LocationChallenges);

public sealed record HuntQuizDto(List<HuntQuestionDto> Questions, double Latitude, double Longitude, int RangeInMeters);

public sealed record HuntQuestionDto(Guid Id, string Text, List<HuntAnswerOptionDto> Options);

public sealed record HuntLocationChallengeDto(
    int OrderNumber, double StartLatitude, double StartLongitude, List<HuntHiddenLocationDto> HiddenLocations);

public sealed record HuntHiddenLocationDto(Guid PointId, double Latitude, double Longitude, string ImageAddress);
