using Games.Application.TreasureHuntAuthoring;
using Games.Application.TreasureHuntPlaying;
using Games.Application.TreasureHunts;
using Games.Domain.TreasureHunts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TreasureHunts;

internal sealed class TreasureHuntReadRepository : ITreasureHuntReadRepository
{
    private readonly GamesDbContext _context;

    public TreasureHuntReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<List<TreasureHuntDto>> GetAllAsync()
    {
        return _context.TreasureHunts.AsNoTracking()
            .OrderBy(hunt => hunt.Name).ThenBy(hunt => hunt.Id)
            .Select(hunt => new TreasureHuntDto(hunt.Id, hunt.Name, hunt.Status, hunt.XpReward))
            .ToListAsync();
    }

    public Task<TreasureHuntDetailsDto?> GetDetailsAsync(Guid id)
    {
        return _context.TreasureHunts.AsNoTracking()
            .Where(hunt => hunt.Id == id)
            .Select(hunt => new TreasureHuntDetailsDto(
                hunt.Id,
                hunt.Name,
                hunt.Description,
                hunt.XpReward,
                hunt.Status,
                new HuntQuizDto(
                    hunt.Quiz.Questions
                        .Select(question => new HuntQuestionDto(
                            question.Id,
                            question.Text,
                            question.Options
                                .Select(option => new HuntAnswerOptionDto(option.Text, option.IsCorrect))
                                .ToList()))
                        .ToList(),
                    hunt.Quiz.Location.Latitude,
                    hunt.Quiz.Location.Longitude,
                    hunt.Quiz.RangeInMeters),
                hunt.LocationChallenges
                    .OrderBy(challenge => challenge.OrderNumber)
                    .Select(challenge => new HuntLocationChallengeDto(
                        challenge.OrderNumber,
                        challenge.StartLatitude,
                        challenge.StartLongitude,
                        challenge.HiddenLocations
                            .OrderBy(point => point.PointId)
                            .Select(point => new HuntHiddenLocationDto(
                                point.PointId, point.Latitude, point.Longitude, point.ImageAddress))
                            .ToList()))
                    .ToList()))
            .SingleOrDefaultAsync();
    }

    // Price and purchase live in the Payment module and are filled in by the queries class.
    public Task<List<PublishedTreasureHuntDto>> GetPublishedAsync()
    {
        return _context.TreasureHunts.AsNoTracking()
            .Where(hunt => hunt.Status == TreasureHuntStatus.Published)
            .OrderBy(hunt => hunt.Name).ThenBy(hunt => hunt.Id)
            .Select(hunt => new PublishedTreasureHuntDto(
                hunt.Id, hunt.Name, hunt.Description, hunt.XpReward, 1 + hunt.LocationChallenges.Count(), null, false))
            .ToListAsync();
    }
}
