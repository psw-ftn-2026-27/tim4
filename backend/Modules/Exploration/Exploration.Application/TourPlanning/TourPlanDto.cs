using Exploration.Domain.Tours;

namespace Exploration.Application.TourPlanning;

// Details is null for a tourist who has not bought the tour, who sees only the rating.
public sealed record TourPlanDto(StoryRating Rating, TourPlanDetailsDto? Details);
