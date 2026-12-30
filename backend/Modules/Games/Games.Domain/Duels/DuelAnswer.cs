namespace Games.Domain.Duels;

// Whether the answer is correct is decided by the duel when the answer arrives, against its copy of the question.
public sealed record DuelAnswer
{
    public Guid PlayerId { get; private init; }
    public IReadOnlyList<int> Selected { get; private init; }
    public DateTime AnsweredAt { get; private init; }
    public bool IsCorrect { get; private init; }

    private DuelAnswer()
    {
        Selected = null!;
    }

    internal DuelAnswer(Guid playerId, IReadOnlyList<int> selected, DateTime answeredAt, bool isCorrect)
    {
        PlayerId = playerId;
        Selected = selected.ToList();
        AnsweredAt = answeredAt;
        IsCorrect = isCorrect;
    }
}
