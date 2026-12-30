using Games.Application.Duels;
using Games.Application.Quizzes;
using Games.Domain.Duels;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Application.DuelPlaying;

public sealed class DuelPlayingService
{
    private readonly IDuelRepository _duels;
    private readonly IQuizRepository _quizzes;
    private readonly DuelOpening _opening;
    private readonly IUnitOfWork _unitOfWork;

    public DuelPlayingService(IDuelRepository duels, IQuizRepository quizzes, DuelOpening opening,
        IUnitOfWork unitOfWork)
    {
        _duels = duels;
        _quizzes = quizzes;
        _opening = opening;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> OpenAsync(Guid playerId, OpenDuelDto dto)
    {
        var quiz = await GetQuizAsync(dto.QuizId);
        var now = DateTime.UtcNow;
        var playerDuels = await _duels.GetOpenOrInProgressByPlayerAsync(playerId);
        var openCodes = await _duels.GetCodesOfOpenDuelsAsync(now);

        var duel = _opening.Open(quiz, playerId, new Location(dto.Latitude, dto.Longitude), playerDuels, openCodes,
            now);
        _duels.Add(duel);
        await _unitOfWork.SaveChangesAsync();
        return duel.Id;
    }

    public async Task<Guid> JoinByCodeAsync(Guid playerId, JoinDuelDto dto)
    {
        var code = new DuelCode(dto.Code);
        var now = DateTime.UtcNow;
        var duel = await _duels.GetOpenByCodeAsync(code, now)
            ?? throw new NotFoundException("Otvoren duel sa tim kodom ne postoji.");
        var quiz = await GetQuizAsync(duel.QuizId);
        var playerDuels = await _duels.GetOpenOrInProgressByPlayerAsync(playerId);

        _opening.JoinByCode(duel, quiz, playerId, new Location(dto.Latitude, dto.Longitude), playerDuels, now);
        await _unitOfWork.SaveChangesAsync();
        return duel.Id;
    }

    public async Task CancelAsync(Guid duelId, Guid playerId)
    {
        var duel = await GetDuelAsync(duelId);

        duel.Cancel(playerId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AnswerAsync(Guid duelId, Guid playerId, AnswerDuelDto dto)
    {
        var duel = await GetDuelAsync(duelId);

        duel.Answer(playerId, dto.SelectedOptions, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task SurrenderAsync(Guid duelId, Guid playerId)
    {
        var duel = await GetDuelAsync(duelId);

        duel.Surrender(playerId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Duel> GetDuelAsync(Guid duelId)
    {
        return await _duels.GetByIdAsync(duelId)
            ?? throw new NotFoundException("Duel ne postoji.");
    }

    private async Task<Quiz> GetQuizAsync(Guid quizId)
    {
        return await _quizzes.GetByIdAsync(quizId)
            ?? throw new NotFoundException("Kviz ne postoji.");
    }
}
