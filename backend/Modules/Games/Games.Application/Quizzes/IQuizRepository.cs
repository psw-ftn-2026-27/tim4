using Games.Domain.Quizzes;

namespace Games.Application.Quizzes;

public interface IQuizRepository
{
    Task<Quiz?> GetByIdAsync(Guid id);
    // The quizzes among the given IDs that still exist, in no guaranteed order.
    Task<List<Quiz>> GetByIdsAsync(IReadOnlyCollection<Guid> ids);
    void Add(Quiz quiz);
    void Remove(Quiz quiz);
}
