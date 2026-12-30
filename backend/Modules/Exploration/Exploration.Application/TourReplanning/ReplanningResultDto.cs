using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourReplanning;

// Only the status of the session after the change: in progress when places are left, otherwise completed or
// abandoned. The page reads the new plan through the queries.
public sealed record ReplanningResultDto(TourExecutionStatus Status);
