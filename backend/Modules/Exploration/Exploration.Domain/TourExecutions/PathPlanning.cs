using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// Planning the path needs the conditions of the tour's places and, once the tour is started, what the
// session has reached and which places are closed for it. So the rules live here and not in one of the two
// aggregates. closedPlaceIds are key points and alternatives, whatever the conditions of the tour say.
public sealed class PathPlanning
{
    // How long every place in a plan must stay open after the tourist arrives.
    private static readonly TimeSpan PlannedStay = TimeSpan.FromMinutes(45);

    // An author can enter any duration, so the way between two places is limited to a year; otherwise
    // the arrival could pass the last date a DateTime can hold.
    private const double MaximumMinutesOnTheWay = 365 * 24 * 60;

    // The tour adjusted to a departure: an available key point is kept, an unavailable one is replaced by
    // its first available alternative or dropped. The first visited place is reached at departure.
    public TourPlan PlanFor(Tour tour, Departure departure, IReadOnlyCollection<Guid> closedPlaceIds)
    {
        if (closedPlaceIds.Any(placeId => !tour.HasPlace(placeId)))
        {
            throw new DomainException("Mesto koje izostavljate ne pripada ovoj turi.");
        }

        var stops = PlanStops(tour.KeyPoints, null, departure.Moment, MinutesPerKm(tour, departure.Transport), closedPlaceIds, []);
        return new TourPlan(departure.Moment, departure.Transport, stops);
    }

    // The plan of a session changed from now on: the stops up to the last reached one stay, and the rest of
    // the tour is planned again from the tourist's last recorded position, by the latest conditions and
    // without any place closed for the session. A place for which the tourist declined the author's change stays
    // whatever its conditions, unless it is closed for the session. now has the tourist's offset.
    public ExecutionPlan PlanRest(Tour tour, TourExecution execution, IReadOnlyCollection<Guid> newlyClosedPlaceIds,
        DateTimeOffset now)
    {
        var plan = execution.GetPlan();
        var passedCount = plan.Stops
            .Select((stop, index) => execution.HasReached(stop.KeyPointId) ? index + 1 : 0)
            .Max();
        var closedPlaceIds = execution.ClosedPlaces.Select(closed => closed.PlaceId).Concat(newlyClosedPlaceIds).ToList();
        var keptStops = execution.RemainingStops()
            .Where(stop => execution.HasDeclined(stop.PlaceId, PlanChangeCause.AuthorChange, now)
                && !closedPlaceIds.Contains(stop.PlaceId))
            .ToList();
        var position = execution.WalkedPositions.LastOrDefault()?.Location ?? execution.StartLocation;

        var passed = plan.Stops.Take(passedCount).Select(stop => Passed(stop, execution, now.Offset));
        var rest = PlanStops(
            plan.Stops.Skip(passedCount).Select(stop => tour.GetKeyPoint(stop.KeyPointId)),
            position, now.DateTime, MinutesPerKm(tour, plan.Transport), closedPlaceIds, keptStops);
        return new ExecutionPlan(plan.Transport, now.DateTime, passed.Concat(rest.Select(ExecutionStop.Of)).ToList());
    }

    // The places left in the plan that the author has made unavailable at their planned arrival, or that
    // another tourist reported on this day, without the changes the tourist declined. A session without a
    // plan has none. now has the tourist's offset.
    public IReadOnlyList<PlanWarning> FindWarnings(Tour tour, TourExecution execution,
        IReadOnlyList<PlaceReport> reports, DateTimeOffset now)
    {
        var warnings = new List<PlanWarning>();
        foreach (var stop in execution.RemainingStops())
        {
            var reason = tour.AvailabilityOf(stop.PlaceId).ReasonUnavailableFor(stop.Arrival, PlannedStay);
            if (reason is not null && !execution.HasDeclined(stop.PlaceId, PlanChangeCause.AuthorChange, now))
            {
                warnings.Add(new PlanWarning(stop.KeyPointId, stop.PlaceId, PlanChangeCause.AuthorChange, reason.Value, null));
            }

            var lastReport = reports
                .Where(report => report.PlaceId == stop.PlaceId && report.Warns(execution.TouristId, now))
                .MaxBy(report => report.ReportedAt);
            if (lastReport is not null && !execution.HasDeclined(stop.PlaceId, PlanChangeCause.TouristReport, now))
            {
                warnings.Add(new PlanWarning(stop.KeyPointId, stop.PlaceId, PlanChangeCause.TouristReport,
                    UnavailabilityReason.ReportedClosed, lastReport.ReportedAt));
            }
        }
        return warnings;
    }

    // The story of the whole session, its reached and its remaining stops together.
    public StoryRating RateStory(Tour tour, ExecutionPlan plan)
    {
        var dropped = plan.Stops
            .Where(stop => !stop.IsVisited)
            .Select(stop => tour.GetKeyPoint(stop.KeyPointId))
            .ToList();
        return TourPlan.Rate(plan.Stops.Count(stop => stop.IsVisited), dropped);
    }

    // The real arrival replaces the planned one, so the changed plan never starts before a place that was
    // reached earlier than planned.
    private static ExecutionStop Passed(ExecutionStop stop, TourExecution execution, TimeSpan offset)
    {
        var reached = execution.ReachedKeyPoints.SingleOrDefault(reached => reached.KeyPointId == stop.KeyPointId);
        var arrival = reached is null ? stop.Arrival : new DateTimeOffset(reached.ReachedAt, TimeSpan.Zero).ToOffset(offset).DateTime;
        return new ExecutionStop(stop.KeyPointId, stop.AlternativeId, stop.Outcome, stop.Reason, arrival);
    }

    // The pace of the whole tour, over the straight lines between its key points.
    private static double MinutesPerKm(Tour tour, TransportMode transport)
    {
        var transportTime = tour.TransportTimes.SingleOrDefault(time => time.Transport == transport)
            ?? throw new DomainException("Izaberite način kretanja za koji tura ima uneto trajanje.");

        var distanceInKm = tour.KeyPoints
            .Zip(tour.KeyPoints.Skip(1), (from, to) => from.Location.DistanceInKm(to.Location))
            .Sum();
        return distanceInKm == 0 ? 0 : transportTime.Minutes / distanceInKm;
    }

    // The tourist is at the position at the given moment; without a position they are at the first place.
    // keptStops are the stops of the current plan that stay as they are, only with a new arrival.
    private static List<PlannedStop> PlanStops(IEnumerable<KeyPoint> keyPoints, Location? position, DateTime moment,
        double minutesPerKm, IReadOnlyCollection<Guid> closedPlaceIds, IReadOnlyCollection<ExecutionStop> keptStops)
    {
        var stops = new List<PlannedStop>();
        foreach (var keyPoint in keyPoints)
        {
            var keptStop = keptStops.SingleOrDefault(kept => kept.KeyPointId == keyPoint.Id);
            var stop = keptStop is null
                ? PlanStop(keyPoint, position, moment, minutesPerKm, closedPlaceIds)
                : KeepStop(keyPoint, keptStop, position, moment, minutesPerKm);
            stops.Add(stop);
            if (stop.IsVisited)
            {
                position = stop.VisitedLocation;
                moment = stop.Arrival;
            }
        }
        return stops;
    }

    private static PlannedStop PlanStop(KeyPoint keyPoint, Location? position, DateTime moment, double minutesPerKm,
        IReadOnlyCollection<Guid> closedPlaceIds)
    {
        var arrival = ArrivalAt(keyPoint.Location, position, moment, minutesPerKm);
        var reason = closedPlaceIds.Contains(keyPoint.Id)
            ? UnavailabilityReason.ReportedClosed
            : keyPoint.Availability.ReasonUnavailableFor(arrival, PlannedStay);
        if (reason is null)
        {
            return new PlannedStop(keyPoint, arrival, arrival, PlannedStopOutcome.Kept, null, null);
        }

        foreach (var alternative in keyPoint.Alternatives.Where(alternative => !closedPlaceIds.Contains(alternative.Id)))
        {
            // The way to the alternative takes its own time, so it is checked at its own arrival.
            var alternativeArrival = ArrivalAt(alternative.Location, position, moment, minutesPerKm);
            if (alternative.Availability.IsOpenFor(alternativeArrival, PlannedStay))
            {
                return new PlannedStop(keyPoint, alternativeArrival, arrival, PlannedStopOutcome.Replaced, alternative, reason);
            }
        }

        return new PlannedStop(keyPoint, arrival, arrival, PlannedStopOutcome.Dropped, null, reason);
    }

    private static PlannedStop KeepStop(KeyPoint keyPoint, ExecutionStop keptStop, Location? position, DateTime moment,
        double minutesPerKm)
    {
        var alternative = keyPoint.Alternatives.SingleOrDefault(alternative => alternative.Id == keptStop.AlternativeId);
        var keyPointArrival = ArrivalAt(keyPoint.Location, position, moment, minutesPerKm);
        var arrival = alternative is null
            ? keyPointArrival
            : ArrivalAt(alternative.Location, position, moment, minutesPerKm);
        return new PlannedStop(keyPoint, arrival, keyPointArrival, keptStop.Outcome, alternative, keptStop.Reason);
    }

    private static DateTime ArrivalAt(Location place, Location? position, DateTime moment, double minutesPerKm) =>
        position is null
            ? moment
            : moment.AddMinutes(Math.Min(position.DistanceInKm(place) * minutesPerKm, MaximumMinutesOnTheWay));
}
