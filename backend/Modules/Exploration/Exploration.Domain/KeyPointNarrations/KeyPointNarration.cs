using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// The spoken story of one key point: the versions the author made and the one tourists hear.
// It is changed through NarrationEditing, which knows the rules that need the tour.
public sealed class KeyPointNarration : AggregateRoot
{
    public const int MaximumTakes = 5;

    private readonly List<NarrationTake> _takes = [];

    public Guid TourId { get; private set; }
    public Guid KeyPointId { get; private set; }
    // In the order they were made.
    public IReadOnlyList<NarrationTake> Takes => _takes;
    public Guid? ActiveTakeId { get; private set; }

    public NarrationTake? ActiveTake => _takes.SingleOrDefault(take => take.Id == ActiveTakeId);

    // A narration with takes but none chosen would leave tourists without a story at that key point.
    public bool IsReady => _takes.Count == 0 || ActiveTakeId is not null;

    private KeyPointNarration() { }

    internal KeyPointNarration(Guid tourId, Guid keyPointId)
        : base(Guid.NewGuid())
    {
        TourId = tourId;
        KeyPointId = keyPointId;
    }

    internal void EnsureRoomForTake()
    {
        if (_takes.Count >= MaximumTakes)
        {
            throw new DomainException($"Ključna tačka može imati najviše {MaximumTakes} verzija priče.");
        }
    }

    internal NarrationTake AddTake(NarrationTakeContent content, DateTime now)
    {
        EnsureRoomForTake();

        var take = new NarrationTake(content, now);
        _takes.Add(take);
        return take;
    }

    // Removing the take tourists hear leaves no take chosen, so the author has to choose again.
    internal void RemoveTake(Guid takeId)
    {
        _takes.Remove(GetTake(takeId));
        if (ActiveTakeId == takeId)
        {
            ActiveTakeId = null;
        }
    }

    internal void ChooseActiveTake(Guid takeId)
    {
        ActiveTakeId = GetTake(takeId).Id;
    }

    internal void TrimTake(Guid takeId, AudioTrim trim)
    {
        GetTake(takeId).TrimTo(trim);
    }

    internal void RemoveTakeTrim(Guid takeId)
    {
        GetTake(takeId).RemoveTrim();
    }

    public NarrationTake GetTake(Guid takeId) =>
        _takes.SingleOrDefault(take => take.Id == takeId)
        ?? throw new NotFoundException("Verzija priče ne postoji.");
}
