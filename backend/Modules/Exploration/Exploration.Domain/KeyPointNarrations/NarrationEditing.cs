using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// The story of a key point may change only while its tour is a draft, the same as the key point
// itself, and only by the tour's author. Those rules need the tour, so they live here and not in
// the narration.
public sealed class NarrationEditing
{
    // Returns the narration the take was added to: the given one, or a new one the caller adds.
    public KeyPointNarration AddTake(Tour tour, Guid keyPointId, Guid authorId, KeyPointNarration? narration,
        NarrationTakeContent content, DateTime now)
    {
        EnsureCanAddTake(tour, keyPointId, authorId, narration);

        narration ??= new KeyPointNarration(tour.Id, keyPointId);
        narration.AddTake(content, now);
        return narration;
    }

    // The same checks AddTake makes, for a caller that must know before it pays for the audio:
    // speech synthesis costs money, so a take that would be refused is not synthesized.
    public void EnsureCanAddTake(Tour tour, Guid keyPointId, Guid authorId, KeyPointNarration? narration)
    {
        EnsureEditable(tour, authorId);
        tour.GetKeyPoint(keyPointId);

        if (narration is not null)
        {
            EnsureBelongs(tour, keyPointId, narration);
            narration.EnsureRoomForTake();
        }
    }

    public void RemoveTake(Tour tour, Guid authorId, KeyPointNarration narration, Guid takeId)
    {
        EnsureEditable(tour, authorId);
        EnsureBelongs(tour, narration.KeyPointId, narration);

        narration.RemoveTake(takeId);
    }

    public void ChooseActiveTake(Tour tour, Guid authorId, KeyPointNarration narration, Guid takeId)
    {
        EnsureEditable(tour, authorId);
        EnsureBelongs(tour, narration.KeyPointId, narration);

        narration.ChooseActiveTake(takeId);
    }

    public void TrimTake(Tour tour, Guid authorId, KeyPointNarration narration, Guid takeId, AudioTrim trim)
    {
        EnsureEditable(tour, authorId);
        EnsureBelongs(tour, narration.KeyPointId, narration);

        narration.TrimTake(takeId, trim);
    }

    public void RemoveTakeTrim(Tour tour, Guid authorId, KeyPointNarration narration, Guid takeId)
    {
        EnsureEditable(tour, authorId);
        EnsureBelongs(tour, narration.KeyPointId, narration);

        narration.RemoveTakeTrim(takeId);
    }

    private static void EnsureEditable(Tour tour, Guid authorId)
    {
        // Another author's tour is reported as missing, the same as in the rest of tour authoring.
        if (tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tour.Id} does not exist.");
        }
        if (tour.Status != TourStatus.Draft)
        {
            throw new DomainException("Priča ključne tačke može da se menja samo dok je tura nacrt.");
        }
    }

    private static void EnsureBelongs(Tour tour, Guid keyPointId, KeyPointNarration narration)
    {
        if (narration.TourId != tour.Id || narration.KeyPointId != keyPointId)
        {
            throw new DomainException("Priča ne pripada ovoj ključnoj tački.");
        }
        tour.GetKeyPoint(keyPointId);
    }
}
