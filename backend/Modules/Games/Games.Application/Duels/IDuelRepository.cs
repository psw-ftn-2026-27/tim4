using Games.Domain.Duels;

namespace Games.Application.Duels;

public interface IDuelRepository
{
    Task<Duel?> GetByIdAsync(Guid id);

    // Null when the duel does not exist or the player is not one of its participants.
    Task<Duel?> GetForParticipantAsync(Guid duelId, Guid playerId);

    // Only an open duel that has not expired at now.
    Task<Duel?> GetOpenByCodeAsync(DuelCode code, DateTime now);

    // The open and in-progress duels in which the player is the creator or the opponent, expired and finished
    // ones included, because Duel.IsExpired and Duel.IsFinished derive those from the time.
    Task<List<Duel>> GetOpenOrInProgressByPlayerAsync(Guid playerId);

    // Every duel in which the player is the creator or the opponent, with its rounds, whatever its status.
    Task<List<Duel>> GetByParticipantAsync(Guid playerId);

    // Every duel the two players played against each other, with its rounds, whoever of them opened it.
    Task<List<Duel>> GetBetweenAsync(Guid playerId, Guid opponentId);

    // The codes of the open duels that have not expired at now.
    Task<List<DuelCode>> GetCodesOfOpenDuelsAsync(DateTime now);

    void Add(Duel duel);
}
