using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.Tours;

namespace Exploration.Application.Tours;

public interface ITourRepository
{
    Task<Tour?> GetByIdAsync(Guid id);
    // Leaves out the IDs of tours that do not exist.
    Task<List<Tour>> GetByIdsAsync(List<Guid> ids);
    // Every tour published within the period, whatever its state now.
    Task<List<Tour>> GetPublishedInAsync(SearchPeriod period);
    void Add(Tour tour);
}
