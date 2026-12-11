using Exploration.Domain.KeyPointNarrations;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// Publishing needs the tour and the stories of its key points, so the rule that every story has
// a chosen take lives here and not in the tour.
public sealed class TourPublishing
{
    public void Publish(Tour tour, IReadOnlyList<KeyPointNarration> narrations, TourPricing pricing,
        IReadOnlyCollection<KeyPointChallenge> availableChallenges)
    {
        // A story of a key point that was removed stays out of the check; tourists never reach it.
        var keyPointIds = tour.KeyPoints.Select(keyPoint => keyPoint.Id).ToHashSet();
        if (narrations.Any(narration => narration.TourId == tour.Id
            && keyPointIds.Contains(narration.KeyPointId)
            && !narration.IsReady))
        {
            throw new DomainException("Tura se ne može objaviti dok neka ključna tačka ima verzije priče, a nijedna nije izabrana.");
        }

        tour.Publish(pricing, availableChallenges);
    }
}
