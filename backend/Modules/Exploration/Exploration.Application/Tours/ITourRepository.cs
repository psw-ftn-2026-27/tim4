using Exploration.Domain.Tours;

namespace Exploration.Application.Tours;

public interface ITourRepository
{
    Task<Tour?> GetByIdAsync(Guid id);
    // Leaves out the IDs of tours that do not exist.
    Task<List<Tour>> GetByIdsAsync(List<Guid> ids);
    void Add(Tour tour);
}
