using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PlayerExperience;
using Games.Domain.Experience;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PlayerExperience;

public sealed class PlayerExperienceQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/experience";

    public PlayerExperienceQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_sees_the_sum_of_all_xp_they_earned()
    {
        var userId = WellKnownUsers.SecondExplorer;
        using var client = Factory.CreateClientFor(userId, "explorer");
        var expectedXp = EarnedXpSeed.All.Where(award => award.UserId == userId).Sum(award => award.Xp);

        using var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TotalXpDto>(JsonOptions);
        body!.TotalXp.Should().Be(expectedXp);
    }

    [Fact]
    public async Task Explorer_who_has_earned_nothing_sees_zero_xp()
    {
        using var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        using var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TotalXpDto>(JsonOptions);
        body!.TotalXp.Should().Be(0);
    }

    [Fact]
    public async Task Explorer_sees_only_their_xp_awards_with_sources_and_dates()
    {
        var userId = WellKnownUsers.SecondExplorer;
        using var client = Factory.CreateClientFor(userId, "explorer");
        var expected = EarnedXpSeed.All.Where(award => award.UserId == userId)
            .OrderByDescending(award => award.EarnedAt)
            .Select(award => new XpAwardDto(award.Id, award.Source, award.SourceId, award.Xp, award.EarnedAt,
                award.Source switch
                {
                    XpSource.Location => LocationChallengeSeed.All.Single(challenge => challenge.Id == award.SourceId).Name,
                    XpSource.Quiz => QuizSeed.PublishedMonasteriesQuiz.Name,
                    XpSource.Social => SocialChallengeSeed.PublishedAllDay.Name,
                    _ => null
                }));

        using var response = await client.GetAsync($"{Url}/history");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var history = await response.Content.ReadFromJsonAsync<PageResult<XpAwardDto>>(JsonOptions);
        history!.Items.Should().Equal(expected);
    }

    [Fact]
    public async Task Explorer_sees_all_title_thresholds_even_without_awards()
    {
        using var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var expected = TitleProgress.Thresholds
            .Select(threshold => new TitleThresholdDto(threshold.Title, threshold.RequiredXp));

        using var response = await client.GetAsync($"{Url}/titles");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var titles = await response.Content.ReadFromJsonAsync<TitleProgressDto>(JsonOptions);
        titles!.Thresholds.Should().Equal(expected);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_see_their_xp(string? role, HttpStatusCode expected)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        using var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Explorer_sees_only_their_own_badges_with_name_image_place_and_hunt()
    {
        var userId = WellKnownUsers.Explorer;
        using var client = Factory.CreateClientFor(userId, "explorer");
        var expected = BadgeSeed.All.Where(badge => badge.UserId == userId)
            .OrderByDescending(badge => badge.AwardedAt)
            .Select(badge => new BadgeDto(badge.Id, badge.Name(), badge.Place.ImageUrl(), badge.Place.Value,
                badge.HuntId, badge.HuntName, badge.AwardedAt));

        using var response = await client.GetAsync($"{Url}/badges");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var badges = await response.Content.ReadFromJsonAsync<List<BadgeDto>>(JsonOptions);
        badges.Should().Equal(expected);
    }
}
