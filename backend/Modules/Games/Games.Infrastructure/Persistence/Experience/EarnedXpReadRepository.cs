using Games.Application.Experience;
using Games.Application.PlayerExperience;
using Games.Domain.Experience;
using Games.Domain.SocialChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.Experience;

internal sealed class EarnedXpReadRepository : IEarnedXpReadRepository
{
    private readonly GamesDbContext _context;

    public EarnedXpReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    public async Task<TotalXpDto> GetTotalXpAsync(Guid userId)
    {
        var totalXp = await AwardsFor(userId).SumAsync(award => award.Xp);
        return new TotalXpDto(totalXp);
    }

    public async Task<PageResult<XpAwardDto>> GetHistoryAsync(Guid userId, int page, int pageSize)
    {
        var awards = AwardsFor(userId);
        var totalCount = await awards.CountAsync();
        var requestedPage = awards.OrderByDescending(award => award.EarnedAt).ThenByDescending(award => award.Id)
            .Skip((page - 1) * pageSize).Take(pageSize);
        var items = await requestedPage.Select(award => new XpAwardDto(
            award.Id, award.Source, award.SourceId, award.Xp, award.EarnedAt,
            award.Source == XpSource.Quiz ? _context.Quizzes
                .Where(quiz => quiz.Id == award.SourceId &&
                    _context.QuizAttempts.Any(attempt => attempt.QuizId == quiz.Id &&
                        attempt.PlayerId == userId && attempt.CompletedAt != null))
                .Select(quiz => quiz.Name).FirstOrDefault()
            : award.Source == XpSource.Location ? _context.LocationChallenges
                .Where(challenge => challenge.Id == award.SourceId).Select(challenge => challenge.Name).FirstOrDefault()
            : award.Source == XpSource.Social ? _context.SocialChallenges
                .Where(challenge => challenge.Id == award.SourceId && challenge.Status == SocialChallengeStatus.Published)
                .Select(challenge => challenge.Name).FirstOrDefault()
            : null)).ToListAsync();
        return new PageResult<XpAwardDto>(items, totalCount);
    }

    public Task<List<XpAwardDto>> GetChronologicalAwardsAsync(Guid userId)
    {
        return AwardsFor(userId).OrderBy(award => award.EarnedAt).ThenBy(award => award.Id)
            .Select(award => new XpAwardDto(award.Id, award.Source, award.SourceId, award.Xp, award.EarnedAt, null))
            .ToListAsync();
    }

    private IQueryable<EarnedXp> AwardsFor(Guid userId)
    {
        return _context.XpAwards.AsNoTracking().Where(award => award.UserId == userId);
    }
}
