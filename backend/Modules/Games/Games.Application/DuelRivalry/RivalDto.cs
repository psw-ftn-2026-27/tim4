namespace Games.Application.DuelRivalry;

// One opponent on the explorer's list of rivals, with the explorer's wins, losses and draws against them.
// OpponentEmail is filled from the Identity module and stays null for a user it does not know as an explorer.
public sealed record RivalDto(Guid OpponentId, string? OpponentEmail, int Wins, int Losses, int Draws);
