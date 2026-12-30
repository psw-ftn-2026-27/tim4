using Exploration.Domain.KeyPointNarrations;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// Listening needs the session and the key point's story: the session knows which key points can
// be listened to, and the story knows which take the tourist hears and how long it is.
public sealed class NarrationListening
{
    public void Record(TourExecution execution, KeyPointNarration? narration, Guid keyPointId, double listenedSeconds,
        DateTime now)
    {
        var take = ActiveTakeOf(execution, narration, keyPointId)
            ?? throw new DomainException("Ova ključna tačka nema priču.");

        // The seconds count within the part tourists hear, so a trimmed take is measured by its trimmed length.
        execution.RecordListening(keyPointId, take.Id, take.PlayedDurationInSeconds, listenedSeconds, now);
    }

    // A key point without a story says so even before it is reached, so the tourist knows not to wait for one.
    public NarrationStatus StatusOf(TourExecution execution, KeyPointNarration? narration, Guid keyPointId)
    {
        if (ActiveTakeOf(execution, narration, keyPointId) is null)
        {
            return NarrationStatus.NoStory;
        }
        if (!execution.HasReached(keyPointId))
        {
            return NarrationStatus.Unreached;
        }
        return execution.GetListening(keyPointId)?.IsCompleted == true
            ? NarrationStatus.Listened
            : NarrationStatus.NotListened;
    }

    private static NarrationTake? ActiveTakeOf(TourExecution execution, KeyPointNarration? narration, Guid keyPointId)
    {
        // The story tells about the key point itself, so a tourist who does not visit it has none to hear.
        if (narration is null || !execution.Visits(keyPointId))
        {
            return null;
        }
        if (narration.TourId != execution.TourId || narration.KeyPointId != keyPointId)
        {
            throw new DomainException("Priča ne pripada ovoj ključnoj tački ture.");
        }
        return narration.ActiveTake;
    }
}
