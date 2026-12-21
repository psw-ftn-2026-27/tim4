using Games.Application.Experience;
using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHunts;
using Games.Domain.Experience;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Identity.Contracts;
using Payment.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntPlaying;

public sealed class TreasureHuntPlayingQueries
{
    private readonly ITreasureHuntReadRepository _huntReadRepository;
    private readonly ITreasureHuntAttemptReadRepository _attemptReadRepository;
    private readonly ITreasureHuntRepository _hunts;
    private readonly ITreasureHuntAttemptRepository _attempts;
    private readonly IEarnedXpReadRepository _awards;
    private readonly IPaymentApi _paymentApi;
    private readonly IIdentityApi _identityApi;

    public TreasureHuntPlayingQueries(ITreasureHuntReadRepository huntReadRepository,
        ITreasureHuntAttemptReadRepository attemptReadRepository, ITreasureHuntRepository hunts,
        ITreasureHuntAttemptRepository attempts, IEarnedXpReadRepository awards, IPaymentApi paymentApi,
        IIdentityApi identityApi)
    {
        _huntReadRepository = huntReadRepository;
        _attemptReadRepository = attemptReadRepository;
        _hunts = hunts;
        _attempts = attempts;
        _awards = awards;
        _paymentApi = paymentApi;
        _identityApi = identityApi;
    }

    public async Task<List<PublishedTreasureHuntDto>> GetPublishedAsync(Guid userId)
    {
        var hunts = await _huntReadRepository.GetPublishedAsync();
        // One call for the whole list, not one per hunt.
        var prices = await _paymentApi.GetPricesByEntityIdsAsync(hunts.Select(hunt => hunt.Id).ToList());
        var purchasedIds = (await _paymentApi.GetPurchasedEntityIdsAsync(userId)).ToHashSet();
        return hunts
            .Select(hunt => hunt with { Price = prices[hunt.Id], IsPurchased = purchasedIds.Contains(hunt.Id) })
            .ToList();
    }

    // What the explorer sees depends on the rules in HuntAccess (P3) and in the attempt (P7),
    // so the hunt and the attempt are loaded as aggregates and nothing is saved.
    // A hunt that is no longer published stays open to an explorer who has an attempt in it.
    // The page shows the latest attempt, since a new one may follow an abandoned one.
    public async Task<TreasureHuntPlayDto> GetHuntAsync(Guid huntId, Guid userId)
    {
        var hunt = await _hunts.GetByIdAsync(huntId)
            ?? throw new NotFoundException("Potraga ne postoji.");
        var attempt = (await _attempts.GetByHuntAndUserAsync(huntId, userId))
            .MaxBy(item => item.StartedAt);
        if (attempt is null && hunt.Status != TreasureHuntStatus.Published)
        {
            throw new NotFoundException("Potraga ne postoji.");
        }

        var prices = await _paymentApi.GetPricesByEntityIdsAsync([huntId]);
        var isPurchased = await _paymentApi.HasPurchasedAsync(userId, huntId);
        var access = new HuntAccess(prices[huntId], isPurchased);
        var basics = new TreasureHuntPlayDto(hunt.Id, hunt.Name, hunt.Description, hunt.XpReward,
            1 + hunt.LocationChallenges.Count, prices[huntId], isPurchased, hunt.Status != TreasureHuntStatus.Published,
            null, null);
        if (!access.CanSeeContent())
        {
            return basics;
        }

        var startPoint = hunt.StartPoint();
        return basics with
        {
            StartPoint = new HuntStartPointDto(startPoint.Latitude, startPoint.Longitude, hunt.Quiz.RangeInMeters),
            Attempt = attempt is null ? null : await ToAttemptDtoAsync(hunt, attempt)
        };
    }

    public async Task<PageResult<LeaderboardEntryDto>> GetLeaderboardAsync(Guid huntId, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Clamp(page, 1, int.MaxValue / pageSize);
        var leaderboard = await _attemptReadRepository.GetLeaderboardAsync(huntId, page, pageSize);
        var explorers = await _identityApi.GetExplorersByIdsAsync(
            leaderboard.Items.Select(entry => entry.UserId).Distinct().ToList());
        var emails = explorers.ToDictionary(explorer => explorer.Id, explorer => explorer.Email);
        var items = leaderboard.Items
            .Select(entry => entry with { Email = emails.GetValueOrDefault(entry.UserId) })
            .ToList();
        return new PageResult<LeaderboardEntryDto>(items, leaderboard.TotalCount);
    }

    // A challenge is solved exactly when the order after it is unlocked (see IsUnlocked).
    private async Task<HuntAttemptDto> ToAttemptDtoAsync(TreasureHunt hunt, TreasureHuntAttempt attempt)
    {
        var isQuizSolved = attempt.IsUnlocked(TreasureHunt.QuizOrderNumber + 1);
        var quiz = isQuizSolved
            ? null
            : new HuntQuizPlayDto(
                hunt.Quiz.Questions
                    .Select(question => new HuntQuizQuestionDto(question.Id, question.Text,
                        question.Options.Select(option => option.Text).ToList()))
                    .ToList(),
                attempt.QuizAnswers.Count,
                attempt.CorrectQuizAnswerCount(),
                attempt.IsQuizRoundFailed(hunt));
        var locationChallenges = hunt.LocationChallenges
            .Where(challenge => attempt.IsUnlocked(challenge.OrderNumber))
            .OrderBy(challenge => challenge.OrderNumber)
            .Select(challenge =>
            {
                var isSolved = attempt.IsUnlocked(challenge.OrderNumber + 1);
                return new HuntLocationChallengePlayDto(challenge.OrderNumber, isSolved,
                    challenge.HiddenLocations
                        .OrderBy(point => point.PointId)
                        .Select(point => new HuntPointPlayDto(point.PointId, point.ImageAddress,
                            isSolved || attempt.FoundPointIds.Contains(point.PointId)))
                        .ToList());
            })
            .ToList();
        var completion = attempt.CompletedAt is DateTime completedAt
            ? new HuntCompletionDto(completedAt, attempt.Duration()!.Value, hunt.XpReward,
                await NewTitleReachedByAsync(attempt))
            : null;
        return new HuntAttemptDto(attempt.Status, attempt.Deadline, attempt.StartedAt, attempt.CurrentOrder, quiz,
            locationChallenges, completion);
    }

    // The title is not stored: the one reached by the hunt's XP is found by comparing the progress
    // before and after the hunt's award.
    private async Task<PlayerTitle?> NewTitleReachedByAsync(TreasureHuntAttempt attempt)
    {
        var awards = await _awards.GetChronologicalAwardsAsync(attempt.UserId);
        var huntAwardIndex = awards.FindIndex(award =>
            award.Source == XpSource.TreasureHunt && award.SourceId == attempt.HuntId);
        if (huntAwardIndex < 0)
        {
            return null;
        }

        var before = TitleProgress.FromAwards(awards.Take(huntAwardIndex).Select(award => (award.Xp, award.EarnedAt)));
        var after = TitleProgress.FromAwards(awards.Take(huntAwardIndex + 1).Select(award => (award.Xp, award.EarnedAt)));
        return after.CurrentTitle != before.CurrentTitle ? after.CurrentTitle : null;
    }
}
