using Games.Application.Districts;
using Games.Application.Experience;
using Games.Application.QuizAttempts;
using Games.Application.Quizzes;
using Games.Domain.QuizAttempts;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Application.QuizSolving;

public sealed class QuizSolvingService
{
    private readonly IQuizRepository _quizRepository;
    private readonly IQuizAttemptRepository _attemptRepository;
    private readonly XpRecordingService _xpRecording;
    private readonly QuizAnswering _quizAnswering;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DistrictDefenseService _districtDefense;
    private readonly DistrictScoringService _districtScoring;

    public QuizSolvingService(IQuizRepository quizRepository, IQuizAttemptRepository attemptRepository,
        XpRecordingService xpRecording, QuizAnswering quizAnswering, IUnitOfWork unitOfWork,
        DistrictScoringService districtScoring, DistrictDefenseService districtDefense)
    {
        _quizRepository = quizRepository;
        _attemptRepository = attemptRepository;
        _xpRecording = xpRecording;
        _quizAnswering = quizAnswering;
        _unitOfWork = unitOfWork;
        _districtDefense = districtDefense;
        _districtScoring = districtScoring;
    }

    public async Task StartAsync(Guid quizId, Guid playerId, QuizPositionDto position)
    {
        var quiz = await GetQuizAsync(quizId);
        quiz.EnsureCanStart(new Location(position.Latitude, position.Longitude));

        var attempt = await _attemptRepository.GetByQuizAndPlayerAsync(quizId, playerId);
        if (attempt is null)
        {
            _attemptRepository.Add(new QuizAttempt(quizId, playerId));
            await _districtDefense.RecordActivationAsync(playerId, DateTime.UtcNow);
        }
        else
        {
            attempt.EnsureCanContinue();
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AnswerAsync(Guid quizId, Guid playerId, Guid questionId, AnswerDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        var attempt = await _attemptRepository.GetByQuizAndPlayerAsync(quizId, playerId);
        if (attempt is null)
        {
            throw new NotFoundException($"Quiz {quizId} has not been started.");
        }

        var award = _quizAnswering.Answer(quiz, attempt, questionId, dto.SelectedOptions ?? [], DateTime.UtcNow);
        if (award is not null)
        {
            await _districtScoring.RecordAsync(attempt);
        }
        var fulfilledGoals = await _xpRecording.RecordAsync(award is null ? [] : [award]);
        await _unitOfWork.SaveChangesAsync();
        await _xpRecording.CancelExpirationsAsync(fulfilledGoals);
    }

    private async Task<Quiz> GetQuizAsync(Guid quizId)
    {
        var quiz = await _quizRepository.GetByIdAsync(quizId);
        if (quiz is null)
        {
            throw new NotFoundException($"Quiz {quizId} does not exist.");
        }

        return quiz;
    }
}
