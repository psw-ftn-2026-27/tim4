namespace Games.Application.Districts;

public sealed class DistrictDefenseService
{
    private readonly IDistrictRepository _districts;

    public DistrictDefenseService(IDistrictRepository districts)
    {
        _districts = districts;
    }

    public async Task RecordActivationAsync(Guid playerId, DateTime nowUtc)
    {
        var owned = await _districts.GetOwnedByAsync(playerId);
        foreach (var district in owned)
        {
            district.RecordActivation(playerId, nowUtc);
        }
    }
}
