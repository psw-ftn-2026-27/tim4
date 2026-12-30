namespace Exploration.Domain.Tours;

// ReportedClosed is not a condition of the place: a tourist found it closed, so it is left out of a plan.
public enum UnavailabilityReason
{
    TemporarilyClosed,
    OutOfSeason,
    OutsideOpeningHours,
    ClosesBeforeStayEnds,
    ReportedClosed
}
