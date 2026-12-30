using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;

namespace Games.Application.DistrictAuthoring;

public sealed class DistrictChallengeCatalog
{
    private readonly IQuizReadRepository _quizzes;
    private readonly ILocationChallengeReadRepository _locationChallenges;
    private readonly ISocialChallengeReadRepository _socialChallenges;

    public DistrictChallengeCatalog(IQuizReadRepository quizzes, ILocationChallengeReadRepository locationChallenges,
        ISocialChallengeReadRepository socialChallenges)
    {
        _quizzes = quizzes;
        _locationChallenges = locationChallenges;
        _socialChallenges = socialChallenges;
    }

    public async Task<List<DistrictChallengeOptionDto>> GetPublishedAsync()
    {
        var quizzes = await _quizzes.GetPublishedLocationsAsync();
        var locationChallenges = await _locationChallenges.GetPublishedLocationsAsync();
        var socialChallenges = await _socialChallenges.GetPublishedLocationsAsync();
        return quizzes.Select(item => new DistrictChallengeOptionDto(
                item.Id, item.Name, item.Latitude, item.Longitude, "quiz"))
            .Concat(locationChallenges.Select(item => new DistrictChallengeOptionDto(
                item.Id, item.Name, item.Latitude, item.Longitude, "location")))
            .Concat(socialChallenges.Select(item => new DistrictChallengeOptionDto(
                item.Id, item.Name, item.Latitude, item.Longitude, "social")))
            .ToList();
    }
}
