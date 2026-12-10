using Games.Domain.Quizzes;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

public sealed class HuntQuiz : Entity
{
    private const int MinimumQuestionCount = 4;

    private readonly List<HuntQuestion> _questions = [];

    public IReadOnlyList<HuntQuestion> Questions => _questions;
    public Location Location { get; private set; }
    public int RangeInMeters { get; private set; }

    private HuntQuiz()
    {
        Location = null!;
    }

    public HuntQuiz(List<HuntQuestion> questions, Location location, int rangeInMeters)
        : base(Guid.NewGuid())
    {
        if (questions is null || questions.Count < MinimumQuestionCount)
        {
            throw new DomainException($"Kviz potrage mora imati najmanje {MinimumQuestionCount} pitanja.");
        }
        if (location is null)
        {
            throw new DomainException("Kviz potrage mora imati lokaciju.");
        }
        if (rangeInMeters <= 0)
        {
            throw new DomainException("Opseg aktivacije kviza potrage mora biti veći od nule.");
        }

        _questions.AddRange(questions);
        Location = location;
        RangeInMeters = rangeInMeters;
    }
}
