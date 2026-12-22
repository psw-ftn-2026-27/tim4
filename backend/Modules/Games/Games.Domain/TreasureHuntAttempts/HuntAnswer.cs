namespace Games.Domain.TreasureHuntAttempts;

public sealed record HuntAnswer
{
    public Guid QuestionId { get; private init; }
    public bool IsCorrect { get; private init; }

    private HuntAnswer() { }

    public HuntAnswer(Guid questionId, bool isCorrect)
    {
        QuestionId = questionId;
        IsCorrect = isCorrect;
    }
}
