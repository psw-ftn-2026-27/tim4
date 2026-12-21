using Exploration.Application.Tours;

namespace Exploration.Application.TourBrowsing;

// PinLocation is the location of the tour's first key point, shown to the buyer even when that key point
// is hidden until purchase.
// IsInProgress is true only when the tour is the tourist's tour in progress.
// LastCompletedExecutionId is the tourist's most recently completed session of the tour; null when
// the tourist has not completed it.
public sealed record PurchasedTourDto(TourDto Tour, LocationDto PinLocation, bool IsInProgress,
    Guid? LastCompletedExecutionId);
