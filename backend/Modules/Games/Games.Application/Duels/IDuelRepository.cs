using Games.Domain.Duels;

namespace Games.Application.Duels;

public interface IDuelRepository
{
    Task<Duel?> GetByIdAsync(Guid id);

    // Only an open duel that has not expired at now.
    Task<Duel?> GetOpenByCodeAsync(DuelCode code, DateTime now);

    // The open and in-progress duels in which the player is the creator or the opponent, expired ones included.
    Task<List<Duel>> GetOpenOrInProgressByPlayerAsync(Guid playerId);

    // The codes of the open duels that have not expired at now.
    Task<List<DuelCode>> GetCodesOfOpenDuelsAsync(DateTime now);

    void Add(Duel duel);
}
