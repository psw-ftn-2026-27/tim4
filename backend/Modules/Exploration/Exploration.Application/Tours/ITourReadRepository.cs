using Exploration.Application.AlternativeAuthoring;
using Exploration.Application.AvailabilityAuthoring;
using Exploration.Application.KeyPointAuthoring;
using Exploration.Application.TourBrowsing;
using Shared.Domain;

namespace Exploration.Application.Tours;

public interface ITourReadRepository
{
    Task<List<TourDto>> GetByAuthorAsync(Guid authorId);
    Task<PageResult<TourDto>> GetPublishedAsync(PublishedTourSearchDto search, int page, int pageSize);

    // Every published tour meeting the search criteria other than price, discount, and the circle
    // (the length range included), without paging.
    Task<List<TourDto>> GetAllPublishedAsync(PublishedTourSearchDto search);

    // For each of the given tours, the locations of its key points open without purchase, in tour order.
    Task<Dictionary<Guid, List<LocationDto>>> GetVisibleKeyPointLocationsAsync(List<Guid> tourIds);

    // The published and archived tours among the given IDs, each once, ordered by name; other IDs are skipped.
    Task<List<TourDto>> GetPurchasedAsync(List<Guid> tourIds);

    // For each of the given tours, the location of its first key point, whether or not it is open without purchase.
    Task<Dictionary<Guid, LocationDto>> GetFirstKeyPointLocationsAsync(List<Guid> tourIds);

    // Null when the tour does not exist or is neither published nor, when includeArchived is true, archived.
    // Holds every key point with its secret.
    Task<TourDetailsDto?> GetDetailsAsync(Guid tourId, bool includeArchived);

    // Null when the tour does not exist or belongs to another author.
    Task<List<KeyPointDto>?> GetKeyPointsOfAuthoredTourAsync(Guid tourId, Guid authorId);

    // Null when the tour does not exist, belongs to another author, or has no such key point.
    // The details are in the order of the key point.
    Task<KeyPointWithDetailsDto?> GetKeyPointDetailsOfAuthoredTourAsync(Guid tourId, Guid keyPointId, Guid authorId);

    // Null when the tour does not exist or belongs to another author.
    // The key points are in tour order, and their alternatives in order of priority.
    Task<List<KeyPointAvailabilityDto>?> GetAvailabilityOfAuthoredTourAsync(Guid tourId, Guid authorId);

    // Null when the tour does not exist, belongs to another author, or has no such key point.
    // The alternatives are in order of priority.
    Task<List<AlternativeDto>?> GetAlternativesOfAuthoredTourAsync(Guid tourId, Guid keyPointId, Guid authorId);
}
