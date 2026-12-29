using Games.Application.Districts;
using Games.Domain.Districts;
using Games.Domain.LocationChallenges;

namespace Games.Application.DistrictAuthoring;

public sealed class DistrictAuthoringService
{
    private readonly IDistrictRepository _districts;
    private readonly DistrictChallengeCatalog _catalog;
    private readonly IUnitOfWork _unitOfWork;

    public DistrictAuthoringService(IDistrictRepository districts, DistrictChallengeCatalog catalog, IUnitOfWork unitOfWork)
    {
        _districts = districts;
        _catalog = catalog;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(DistrictContentDto content)
    {
        var boundary = (content.Boundary ?? [])
            .Select(point => new ChallengeLocation(point?.Latitude, point?.Longitude))
            .ToList();
        var publishedLocations = (await _catalog.GetPublishedAsync())
            .ToDictionary(item => item.Id, item => new ChallengeLocation(item.Latitude, item.Longitude));

        var district = new District(content.Name, content.Description, boundary,
            content.ChallengeIds ?? [], publishedLocations);
        _districts.Add(district);
        await _unitOfWork.SaveChangesAsync();
        return district.Id;
    }
}
