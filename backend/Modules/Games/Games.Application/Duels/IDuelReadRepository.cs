using Games.Application.DuelPlaying;

namespace Games.Application.Duels;

public interface IDuelReadRepository
{
    // Null when the duel does not exist or the player is not one of its participants.
    Task<DuelDto?> GetForParticipantAsync(Guid duelId, Guid playerId, DateTime now);
}
