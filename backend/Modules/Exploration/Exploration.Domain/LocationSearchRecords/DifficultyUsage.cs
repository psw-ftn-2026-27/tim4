using Exploration.Domain.Tours;

namespace Exploration.Domain.LocationSearchRecords;

public sealed record DifficultyUsage(TourDifficulty Difficulty, int Count);
