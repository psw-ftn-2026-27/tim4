using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Domain.Duels;

// A copy of a quiz question, taken when the duel starts, so a later change of the quiz does not change a duel.
public sealed class DuelQuestion
{
    private readonly List<AnswerOption> _options = [];

    public string Text { get; private set; }
    public IReadOnlyList<AnswerOption> Options => _options.AsReadOnly();

    private DuelQuestion()
    {
        Text = null!;
    }

    internal DuelQuestion(Question question)
    {
        Text = question.Text;
        _options.AddRange(question.Options);
    }

    public IReadOnlyList<int> CorrectOptions()
    {
        return Enumerable.Range(0, _options.Count).Where(index => _options[index].IsCorrect).ToList();
    }

    // An answer is correct when every correct option and no incorrect one is selected.
    public bool IsCorrect(IReadOnlyList<int> selected)
    {
        if (selected.Any(index => index < 0 || index >= _options.Count))
        {
            throw new DomainException("Izabrani odgovor ne postoji.");
        }
        if (selected.Distinct().Count() != selected.Count)
        {
            throw new DomainException("Odgovor se može izabrati samo jednom.");
        }

        return CorrectOptions().SequenceEqual(selected.Order());
    }
}
