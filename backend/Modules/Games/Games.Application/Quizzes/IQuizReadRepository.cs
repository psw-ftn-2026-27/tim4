using Games.Application.ChallengeAvailability;
using Games.Application.QuizAuthoring;
using Games.Application.QuizSolving;

namespace Games.Application.Quizzes;

public interface IQuizReadRepository
{
    Task<List<ChallengeDto>> GetChallengesAsync();
    Task<QuizDto?> GetByIdAsync(Guid id);
    Task<List<QuizMapItemDto>> GetQuizMapAsync(Guid playerId);
    Task<List<ChallengeLocationDto>> GetPublishedLocationsAsync();
    Task<bool> IsPublishedAsync(Guid id);
    Task<(bool IsActive, bool IsCompleted)> GetPlayerProgressAsync(Guid id, Guid playerId);
}
