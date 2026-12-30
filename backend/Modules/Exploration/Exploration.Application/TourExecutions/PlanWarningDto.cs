using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourExecutions;

// A remaining place of the plan that may be closed. PlaceId is what accepting or declining the change takes.
// ReportedAt is set only for a report of another tourist; who reported it is never told.
public sealed record PlanWarningDto(
    Guid PlaceId,
    string PlaceName,
    PlanChangeCause Cause,
    UnavailabilityReason Reason,
    DateTimeOffset? ReportedAt);
