using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// Checking the tourist's position needs the tour's key points and the session, so the rule lives
// here and not in one of the two aggregates. isChallengeSolved tells whether the challenge of the next
// key point is solved, as Games reports it; it is ignored for a key point without a challenge. The tourist
// reaches a key point the plan replaces when near its alternative.
public sealed class TourWalking
{
    private const double ProximityInMeters = 50;

    public PositionCheckOutcome CheckPosition(Tour tour, TourExecution execution, Location position, bool isChallengeSolved, DateTime now)
    {
        execution.RecordPosition(position, now);

        var keyPointIds = tour.KeyPoints.Select(keyPoint => keyPoint.Id).ToList();
        var nextKeyPoint = tour.GetKeyPoint(execution.NextKeyPointId(keyPointIds));
        var place = tour.LocationOf(execution.PlaceIdOf(nextKeyPoint.Id));
        if (place.DistanceInKm(position) * 1000 > ProximityInMeters)
        {
            return PositionCheckOutcome.NotNear;
        }

        var isLast = nextKeyPoint.Id == keyPointIds[^1];
        bool? wasChallengeSolved = nextKeyPoint.Challenge is null ? null : isChallengeSolved;
        execution.ReachKeyPoint(nextKeyPoint.Id, wasChallengeSolved, isLast, now);
        return execution.Status == TourExecutionStatus.Completed ? PositionCheckOutcome.CompletedTour : PositionCheckOutcome.ReachedKeyPoint;
    }
}
