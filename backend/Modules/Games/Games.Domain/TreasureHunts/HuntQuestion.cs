using Games.Domain.Quizzes;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

public sealed class HuntQuestion : Entity
{
    private const int MinimumOptionCount = 2;

    private readonly List<AnswerOption> _options = [];

    public string Text { get; private set; }
    public IReadOnlyList<AnswerOption> Options => _options;

    private HuntQuestion()
    {
        Text = null!;
    }

    public HuntQuestion(string text, List<AnswerOption> options)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("Pitanje kviza potrage mora imati tekst.");
        }
        if (options is null || options.Count < MinimumOptionCount)
        {
            throw new DomainException($"Pitanje kviza potrage mora imati najmanje {MinimumOptionCount} ponuđena odgovora.");
        }
        if (!options.Any(option => option.IsCorrect))
        {
            throw new DomainException("Pitanje kviza potrage mora imati bar jedan tačan odgovor.");
        }
        if (options.All(option => option.IsCorrect))
        {
            throw new DomainException("Pitanje kviza potrage mora imati bar jedan netačan odgovor.");
        }

        Text = text;
        _options.AddRange(options);
    }

    // An answer is correct when exactly the correct options are selected.
    public bool IsAnsweredCorrectly(IReadOnlyList<int> selectedOptions)
    {
        if (selectedOptions.Any(index => index < 0 || index >= _options.Count))
        {
            throw new DomainException("Izabrani odgovor ne postoji.");
        }
        if (selectedOptions.Distinct().Count() != selectedOptions.Count)
        {
            throw new DomainException("Odgovor se može izabrati samo jednom.");
        }

        var correctOptions = Enumerable.Range(0, _options.Count).Where(index => _options[index].IsCorrect);
        return correctOptions.Order().SequenceEqual(selectedOptions.Order());
    }
}
