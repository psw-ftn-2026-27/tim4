using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourBrowsing;

// Price is the price that applies now and RegularPrice the one without a discount. Both are null when
// the tour has no price in Payment yet; zero means the tour is free.
// DiscountPercent is null when the tour has no active discount, and always for the author of the tour.
// PinLocation is the location of the first key point open without purchase, null when the tour has none.
// IsInProgress is true only when the tour is the viewer's tour in progress.
// IsPurchased is true only when the viewer has bought the tour.
// StoryRating is the rating of the story for the searched departure, null when the search has none.
// MissingKeyPoints are the essential key points the tour loses at that departure, null in the same case.
public sealed record PublishedTourDto(TourDto Tour, long? Price, long? RegularPrice, int? DiscountPercent,
    LocationDto? PinLocation, bool IsInProgress, bool IsPurchased, StoryRating? StoryRating,
    MissingKeyPointsDto? MissingKeyPoints);
