namespace Games.Application.TreasureHuntPlaying;

// Email is filled from the Identity module and stays null for a user it no longer knows.
public sealed record LeaderboardEntryDto(Guid UserId, string? Email, TimeSpan Duration, DateTime CompletedAt);
