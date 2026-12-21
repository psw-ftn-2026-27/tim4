using Jobs.Contracts;

namespace Games.Application.Goals;

public sealed class GoalExpirationHandler : IJobHandler
{
    public const string ExpirationKind = "games.istek-cilja";

    private readonly IPersonalGoalRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public GoalExpirationHandler(IPersonalGoalRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public string Kind => ExpirationKind;

    public async Task RunAsync(string key, string payload)
    {
        var goal = await _repository.GetByIdAsync(Guid.Parse(key));
        if (goal is not null && goal.Expire(DateTime.UtcNow))
        {
            await _unitOfWork.SaveChangesAsync();
        }
    }
}
