using Games.Application.Goals;
using Games.Domain.Experience;

namespace Games.Application.Experience;

public sealed class XpRecordingService
{
    private readonly IEarnedXpRepository _awards;
    private readonly IPersonalGoalRepository _goals;

    public XpRecordingService(IEarnedXpRepository awards, IPersonalGoalRepository goals)
    {
        _awards = awards;
        _goals = goals;
    }

    public async Task RecordAsync(EarnedXp award)
    {
        _awards.Add(award);
        var goals = await _goals.GetActiveAsync(award.UserId);
        foreach (var goal in goals)
        {
            goal.RecordActivity(award);
        }
    }
}
