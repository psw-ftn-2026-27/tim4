using Games.Application.Duels;
using Identity.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.DuelPlaying;

public sealed class DuelPlayingQueries
{
    private readonly IDuelReadRepository _duelReadRepository;
    private readonly IIdentityApi _identityApi;

    public DuelPlayingQueries(IDuelReadRepository duelReadRepository, IIdentityApi identityApi)
    {
        _duelReadRepository = duelReadRepository;
        _identityApi = identityApi;
    }

    // Only a participant finds the duel; for anyone else it does not exist.
    public async Task<DuelDto> GetDuelAsync(Guid duelId, Guid playerId)
    {
        var duel = await _duelReadRepository.GetForParticipantAsync(duelId, playerId, DateTime.UtcNow)
            ?? throw new NotFoundException("Duel ne postoji.");
        var participantIds = new[] { duel.CreatorId, duel.OpponentId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();
        var explorers = await _identityApi.GetExplorersByIdsAsync(participantIds);
        var emails = explorers.ToDictionary(explorer => explorer.Id, explorer => explorer.Email);
        return duel with
        {
            CreatorEmail = emails.GetValueOrDefault(duel.CreatorId),
            OpponentEmail = duel.OpponentId is Guid opponentId ? emails.GetValueOrDefault(opponentId) : null
        };
    }
}
