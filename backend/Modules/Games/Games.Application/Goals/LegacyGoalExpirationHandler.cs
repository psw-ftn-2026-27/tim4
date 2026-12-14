using Jobs.Contracts;

namespace Games.Application.Goals;

public sealed class LegacyGoalExpirationHandler : IRecurringJobHandler
{
    private readonly IPersonalGoalRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public LegacyGoalExpirationHandler(IPersonalGoalRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    // Goals created before one-time expiration jobs were introduced still need to expire.
    public string Kind => "games.istek-postojecih-ciljeva";
    public TimeSpan Interval => TimeSpan.FromMinutes(1);

    public async Task RunAsync(string key, string payload)
    {
        var now = DateTime.UtcNow;
        var overdueGoals = await _repository.GetOverdueWithoutExpirationJobAsync(now);
        foreach (var goal in overdueGoals)
        {
            goal.Expire(now);
        }
        await _unitOfWork.SaveChangesAsync();
    }
}
