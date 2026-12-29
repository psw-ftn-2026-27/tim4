using Exploration.Domain.Tours;

namespace Exploration.Application.TourAuthoring;

// The zone is sent only when the author creates the tour from a zone of the search analytics.
public sealed record CreateTourDto(
    string Name,
    string Description,
    TourDifficulty Difficulty,
    List<string> Tags,
    int RecommendedGroupSizeMin,
    int RecommendedGroupSizeMax,
    int? SourceZoneRow = null,
    int? SourceZoneColumn = null);
