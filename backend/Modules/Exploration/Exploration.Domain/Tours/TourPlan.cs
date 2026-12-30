namespace Exploration.Domain.Tours;

// A tour adjusted to one departure: a stop for every key point, in tour order. All moments are in
// local time.
public sealed record TourPlan(
    DateTime Departure,
    TransportMode Transport,
    IReadOnlyList<PlannedStop> Stops)
{
    private const int MinimumVisitedStops = 2;

    // The first visited stop is reached at departure and stays are not counted, so the last arrival
    // is the sum of all legs.
    public TimeSpan Duration => (Stops.LastOrDefault(stop => stop.IsVisited)?.Arrival ?? Departure) - Departure;

    public IReadOnlyList<KeyPoint> MissingEssentialKeyPoints => Stops
        .Where(stop => !stop.IsVisited && !stop.KeyPoint.IsSecondary)
        .Select(stop => stop.KeyPoint)
        .ToList();

    // With fewer places there is no path between them, so there is nothing to tour.
    public bool CanBeToured => Stops.Count(stop => stop.IsVisited) >= MinimumVisitedStops;

    public StoryRating Rating
    {
        get
        {
            if (MissingEssentialKeyPoints.Count > 0 || !CanBeToured)
            {
                return StoryRating.Incomplete;
            }

            return Stops.All(stop => stop.IsVisited) ? StoryRating.Complete : StoryRating.Shortened;
        }
    }
}
