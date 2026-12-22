using Games.Domain.LocationChallenges;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

public sealed class HuntLocationChallenge : Entity
{
    private readonly List<HiddenLocation> _hiddenLocations = [];

    public int OrderNumber { get; private set; }
    public double StartLatitude { get; private set; }
    public double StartLongitude { get; private set; }
    public IReadOnlyList<HiddenLocation> HiddenLocations => _hiddenLocations.AsReadOnly();

    private HuntLocationChallenge() { }

    public HuntLocationChallenge(ChallengeLocation start, List<HiddenLocation> hiddenLocations)
        : base(Guid.NewGuid())
    {
        if (start is null)
        {
            throw new DomainException("Lokacijski izazov potrage mora imati polaznu lokaciju.");
        }
        if (hiddenLocations is null || hiddenLocations.Count == 0 ||
            hiddenLocations.Select(point => point.PointId).Distinct().Count() != hiddenLocations.Count)
        {
            throw new DomainException(
                "Lokacijski izazov potrage mora imati jednu ili više skrivenih tačaka sa različitim identifikatorima.");
        }

        StartLatitude = start.Latitude;
        StartLongitude = start.Longitude;
        _hiddenLocations.AddRange(hiddenLocations);
    }

    internal void AssignOrderNumber(int orderNumber)
    {
        OrderNumber = orderNumber;
    }
}
