namespace Games.Application.DuelPlaying;

// The emails are filled from the Identity module and stay null for a user it does not know as an explorer.
// OpponentId is null while nobody has joined.
public sealed record DuelDto(
    Guid Id,
    string Code,
    DuelState State,
    string QuizName,
    Guid CreatorId,
    string? CreatorEmail,
    Guid? OpponentId,
    string? OpponentEmail);
