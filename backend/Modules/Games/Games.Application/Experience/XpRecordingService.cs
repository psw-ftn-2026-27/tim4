using Games.Application.Goals;
using Games.Domain.Experience;
using Jobs.Contracts;

namespace Games.Application.Experience;

public sealed class XpRecordingService
{
    private readonly IEarnedXpRepository _awards;
    private readonly IPersonalGoalRepository _goals;
    private readonly IJobScheduler _jobScheduler;

    public XpRecordingService(IEarnedXpRepository awards, IPersonalGoalRepository goals, IJobScheduler jobScheduler)
    {
        _awards = awards;
        _goals = goals;
        _jobScheduler = jobScheduler;
    }

    public async Task<List<Guid>> RecordAsync(IReadOnlyList<EarnedXp> awards)
    {
        var fulfilledGoalsWithJobs = new List<Guid>();
        foreach (var award in awards)
        {
            _awards.Add(award);
            var goals = await _goals.GetActiveAsync(award.UserId);
            foreach (var goal in goals)
            {
                if (goal.RecordActivity(award) && goal.HasExpirationJob)
                {
                    fulfilledGoalsWithJobs.Add(goal.Id);
                }
            }
        }
        return fulfilledGoalsWithJobs;
    }

    public async Task CancelExpirationsAsync(IEnumerable<Guid> goalIds)
    {
        foreach (var goalId in goalIds)
        {
            await _jobScheduler.CancelAsync(GoalExpirationHandler.ExpirationKind, goalId.ToString());
        }
    }
}
