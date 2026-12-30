using Exploration.Domain.Tours;

namespace Exploration.Application.Tours;

// The essential key points a tour loses at a departure. A key point the author keeps hidden until the
// purchase is only counted, so its name is not revealed to someone who does not see the whole tour.
public sealed record MissingKeyPointsDto(List<string> Names, int HiddenCount)
{
    public static MissingKeyPointsDto Of(TourPlan plan, bool seesWholeTour)
    {
        var missing = plan.MissingEssentialKeyPoints;
        var names = missing
            .Where(keyPoint => seesWholeTour || keyPoint.IsVisibleWithoutPurchase)
            .Select(keyPoint => keyPoint.Name)
            .ToList();
        return new MissingKeyPointsDto(names, missing.Count - names.Count);
    }
}
