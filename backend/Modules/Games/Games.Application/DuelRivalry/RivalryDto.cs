namespace Games.Application.DuelRivalry;

// The score between the explorer who asks (Player) and one opponent. OpponentEmail is filled from the Identity
// module and stays null for a user it does not know as an explorer. RecentDuels are the latest duels, newest first.
public sealed record RivalryDto(
    Guid OpponentId,
    string? OpponentEmail,
    RivalryScoreDto Player,
    RivalryScoreDto Opponent,
    List<RivalryDuelDto> RecentDuels);
