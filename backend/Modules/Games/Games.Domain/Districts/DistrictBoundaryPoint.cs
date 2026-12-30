using Games.Domain.LocationChallenges;

namespace Games.Domain.Districts;

public sealed class DistrictBoundaryPoint
{
    public int Order { get; private set; }
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }

    private DistrictBoundaryPoint() { }

    internal DistrictBoundaryPoint(int order, ChallengeLocation location)
    {
        Order = order;
        Latitude = location.Latitude;
        Longitude = location.Longitude;
    }
}
