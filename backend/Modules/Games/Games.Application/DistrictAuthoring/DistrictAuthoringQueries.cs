using Games.Application.Districts;

namespace Games.Application.DistrictAuthoring;

public sealed class DistrictAuthoringQueries
{
    private readonly IDistrictReadRepository _districts;
    private readonly DistrictChallengeCatalog _catalog;

    public DistrictAuthoringQueries(IDistrictReadRepository districts, DistrictChallengeCatalog catalog)
    {
        _districts = districts;
        _catalog = catalog;
    }

    public async Task<List<DistrictChallengeOptionDto>> GetAvailableChallengesAsync()
    {
        var assigned = (await _districts.GetAssignedChallengeIdsAsync()).ToHashSet();
        var published = await _catalog.GetPublishedAsync();
        return published.Where(item => !assigned.Contains(item.Id)).OrderBy(item => item.Name).ToList();
    }
}
