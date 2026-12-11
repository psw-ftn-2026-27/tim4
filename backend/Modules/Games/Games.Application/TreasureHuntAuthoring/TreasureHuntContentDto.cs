namespace Games.Application.TreasureHuntAuthoring;

public sealed record TreasureHuntContentDto(
    string Name,
    string Description,
    int XpReward,
    HuntQuizContentDto Quiz,
    List<HuntLocationChallengeContentDto>? LocationChallenges);

public sealed record HuntQuizContentDto(
    List<HuntQuestionContentDto>? Questions, double Latitude, double Longitude, int RangeInMeters);

public sealed record HuntQuestionContentDto(string Text, List<HuntAnswerOptionDto>? Options);

public sealed record HuntLocationChallengeContentDto(
    double? StartLatitude, double? StartLongitude, List<HuntHiddenLocationContentDto>? HiddenLocations);

// Image is a new photo. On edit, a point without a new photo keeps the photo of the existing point PointId.
public sealed record HuntHiddenLocationContentDto(double? Latitude, double? Longitude, byte[]? Image, Guid? PointId);
