using Games.Application.TreasureHunts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntAuthoring;

public sealed class TreasureHuntAuthoringQueries
{
    private readonly ITreasureHuntReadRepository _repository;

    public TreasureHuntAuthoringQueries(ITreasureHuntReadRepository repository)
    {
        _repository = repository;
    }

    public Task<List<TreasureHuntDto>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public async Task<TreasureHuntDetailsDto> GetDetailsAsync(Guid id)
    {
        return await _repository.GetDetailsAsync(id)
            ?? throw new NotFoundException("Potraga ne postoji.");
    }
}
