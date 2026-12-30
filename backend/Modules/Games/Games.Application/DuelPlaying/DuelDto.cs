namespace Games.Application.DuelPlaying;

// The emails are filled from the Identity module and stay null for a user it does not know as an explorer.
// OpponentId is null while nobody has joined. Round is the round that is running, or else the last one that
// ended (in a surrendered duel, the last one that ended before the surrender); it is null while no round has
// run yet. SurrenderedBy is the player who surrendered, null when nobody did.
// WinnerId is set only for a finished duel that is not a draw.
public sealed record DuelDto(
    Guid Id,
    string Code,
    DuelState State,
    string QuizName,
    Guid CreatorId,
    string? CreatorEmail,
    Guid? OpponentId,
    string? OpponentEmail,
    int RoundCount,
    int CreatorScore,
    int OpponentScore,
    DuelRoundDto? Round,
    Guid? WinnerId,
    Guid? SurrenderedBy);
