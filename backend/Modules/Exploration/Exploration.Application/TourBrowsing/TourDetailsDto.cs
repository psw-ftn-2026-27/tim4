using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourBrowsing;

public sealed record TourDetailsDto(
    Guid Id,
    Guid AuthorId,
    string Name,
    string Description,
    TourDifficulty Difficulty,
    List<string> Tags,
    double LengthInKm,
    List<TransportTimeDto> TransportTimes,
    List<TourKeyPointDto> KeyPoints,
    // Price is the price that applies now and RegularPrice the one without a discount. Both are null
    // when the tour has no price in Payment yet; zero means the tour is free.
    long? Price,
    long? RegularPrice,
    // Null when the tour has no active discount, and always for the author of the tour.
    int? DiscountPercent,
    bool IsPurchased,
    bool IsInProgress);
