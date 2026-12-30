using Exploration.Domain.Tours;

namespace Exploration.Application.SearchAnalytics;

public sealed record DifficultyUsageDto(TourDifficulty Difficulty, int Count);
