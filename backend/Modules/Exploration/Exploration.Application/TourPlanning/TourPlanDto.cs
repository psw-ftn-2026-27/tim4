using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourPlanning;

// Details is null for a tourist who has not bought the tour, who sees only the rating and the
// missing essential key points.
public sealed record TourPlanDto(StoryRating Rating, MissingKeyPointsDto MissingKeyPoints, TourPlanDetailsDto? Details);
