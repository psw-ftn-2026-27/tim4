using Games.Application.Badges;
using Games.Application.Experience;
using Games.Domain.Experience;
using Shared.Domain;

namespace Games.Application.PlayerExperience;

public sealed class PlayerExperienceQueries
{
    private readonly IEarnedXpReadRepository _repository;
    private readonly IBadgeReadRepository _badges;

    public PlayerExperienceQueries(IEarnedXpReadRepository repository, IBadgeReadRepository badges)
    {
        _repository = repository;
        _badges = badges;
    }

    public Task<TotalXpDto> GetTotalXpAsync(Guid userId)
    {
        return _repository.GetTotalXpAsync(userId);
    }

    public Task<PageResult<XpAwardDto>> GetHistoryAsync(Guid userId, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Clamp(page, 1, int.MaxValue / pageSize);
        return _repository.GetHistoryAsync(userId, page, pageSize);
    }

    public async Task<TitleProgressDto> GetTitlesAsync(Guid userId)
    {
        var awards = await _repository.GetChronologicalAwardsAsync(userId);
        var titles = TitleProgress.FromAwards(awards.Select(award => (award.Xp, award.EarnedAt)));
        var history = titles.History.Select(title => new ReachedTitleDto(title.Title, title.ReachedAt)).ToList();
        var thresholds = TitleProgress.Thresholds.Select(title => new TitleThresholdDto(title.Title, title.RequiredXp)).ToList();
        return new TitleProgressDto(titles.TotalXp, titles.CurrentTitle, titles.CurrentTitleXp, titles.NextTitle,
            titles.NextTitleXp, history, thresholds);
    }

    public Task<List<BadgeDto>> GetBadgesAsync(Guid userId)
    {
        return _badges.GetByUserAsync(userId);
    }
}
