using Jobs.Contracts;

namespace Games.Application.Districts;

public sealed class DistrictDefenseHandler : IRecurringJobHandler
{
    private readonly IDistrictRepository _districts;
    private readonly IUnitOfWork _unitOfWork;

    public DistrictDefenseHandler(IDistrictRepository districts, IUnitOfWork unitOfWork)
    {
        _districts = districts;
        _unitOfWork = unitOfWork;
    }

    public string Kind => "games.istek-odbrane-kvarta";
    public TimeSpan Interval => TimeSpan.FromMinutes(1);

    public async Task RunAsync(string key, string payload)
    {
        var now = DateTime.UtcNow;
        var due = await _districts.GetDueForDefenseAsync(now);
        foreach (var district in due)
        {
            district.ExpireDefense(now);
        }
        await _unitOfWork.SaveChangesAsync();
    }
}
