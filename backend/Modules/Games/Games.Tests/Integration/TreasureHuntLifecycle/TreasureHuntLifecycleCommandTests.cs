using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TreasureHuntLifecycle;
using Games.Domain.TreasureHunts;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntLifecycle;

public sealed class TreasureHuntLifecycleCommandTests : BaseIntegrationTest
{
    private const string Address = "/api/games/treasure-hunts";

    public TreasureHuntLifecycleCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Paid_hunt_without_a_price_is_not_published_and_stays_a_draft()
    {
        var huntId = TreasureHuntSeed.DraftFortressHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new PublishTreasureHuntDto(HuntPricingType.Paid, null);

        using var response = await client.PostAsJsonAsync($"{Address}/{huntId}/publish", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Single(hunt => hunt.Id == huntId).Status.Should().Be(TreasureHuntStatus.Draft);
    }

    [Fact]
    public async Task Publishing_a_hunt_that_does_not_exist_is_rejected()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var publishedCountBefore = arrangeContext.TreasureHunts.Count(hunt => hunt.Status == TreasureHuntStatus.Published);
        var request = new PublishTreasureHuntDto(HuntPricingType.Free, null);

        using var response = await client.PostAsJsonAsync($"{Address}/{Guid.NewGuid()}/publish", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Count(hunt => hunt.Status == TreasureHuntStatus.Published).Should().Be(publishedCountBefore);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_publish_a_hunt(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();
        var request = new PublishTreasureHuntDto(HuntPricingType.Free, null);

        using var response = await client.PostAsJsonAsync(
            $"{Address}/{TreasureHuntSeed.DraftFortressHunt.Id}/publish", request, JsonOptions);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Administrator_retires_a_published_hunt_and_it_is_stored_as_retired()
    {
        var huntId = TreasureHuntSeed.PublishedDanubeHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync($"{Address}/{huntId}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Single(hunt => hunt.Id == huntId).Status.Should().Be(TreasureHuntStatus.Retired);
    }

    [Fact]
    public async Task Retiring_a_draft_is_rejected_and_the_hunt_stays_a_draft()
    {
        var huntId = TreasureHuntSeed.DraftFortressHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync($"{Address}/{huntId}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Single(hunt => hunt.Id == huntId).Status.Should().Be(TreasureHuntStatus.Draft);
    }

    [Fact]
    public async Task Retiring_a_hunt_that_does_not_exist_is_rejected()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var retiredCountBefore = arrangeContext.TreasureHunts.Count(hunt => hunt.Status == TreasureHuntStatus.Retired);

        using var response = await client.PostAsync($"{Address}/{Guid.NewGuid()}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Count(hunt => hunt.Status == TreasureHuntStatus.Retired).Should().Be(retiredCountBefore);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_retire_a_hunt(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();

        using var response = await client.PostAsync($"{Address}/{TreasureHuntSeed.PublishedDanubeHunt.Id}/retire", null);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Administrator_archives_a_retired_hunt_that_nobody_completed_and_no_badge_is_awarded()
    {
        var huntId = TreasureHuntSeed.RetiredOldTownHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync($"{Address}/{huntId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ArchivedHuntDto>(JsonOptions);
        body!.AwardedBadgeCount.Should().Be(0);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Single(hunt => hunt.Id == huntId).Status.Should().Be(TreasureHuntStatus.Archived);
        context.Badges.Any(badge => badge.HuntId == huntId).Should().BeFalse();
    }

    [Fact]
    public async Task Administrator_archives_a_hunt_and_the_first_three_of_its_leaderboard_get_their_badges()
    {
        var huntId = TreasureHuntSeed.RetiredLakeHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var badgeCountBefore = arrangeContext.Badges.Count();

        using var response = await client.PostAsync($"{Address}/{huntId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ArchivedHuntDto>(JsonOptions);
        body!.AwardedBadgeCount.Should().Be(3);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Single(hunt => hunt.Id == huntId).Status.Should().Be(TreasureHuntStatus.Archived);
        context.Badges.Count().Should().Be(badgeCountBefore + 3);
        context.Badges.Where(badge => badge.HuntId == huntId).ToList()
            .Select(badge => (badge.UserId, badge.Place.Value, badge.HuntName))
            .Should().BeEquivalentTo([
                (WellKnownUsers.SecondExplorer, 1, TreasureHuntSeed.RetiredLakeHunt.Name),
                (WellKnownUsers.Explorer, 2, TreasureHuntSeed.RetiredLakeHunt.Name),
                (TreasureHuntSeed.ThirdExplorer, 3, TreasureHuntSeed.RetiredLakeHunt.Name)
            ]);
    }

    [Fact]
    public async Task Archiving_a_hunt_whose_attempt_is_in_progress_does_not_change_its_state()
    {
        var huntId = TreasureHuntSeed.RetiredCastleHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync($"{Address}/{huntId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Single(hunt => hunt.Id == huntId).Status.Should().Be(TreasureHuntStatus.Retired);
        context.Badges.Any(badge => badge.HuntId == huntId).Should().BeFalse();
    }

    [Fact]
    public async Task Archiving_a_published_hunt_is_rejected_and_the_hunt_stays_published()
    {
        var huntId = TreasureHuntSeed.PublishedDanubeHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync($"{Address}/{huntId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Single(hunt => hunt.Id == huntId).Status.Should().Be(TreasureHuntStatus.Published);
    }

    [Fact]
    public async Task Archiving_a_hunt_that_does_not_exist_is_rejected()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var archivedCountBefore = arrangeContext.TreasureHunts.Count(hunt => hunt.Status == TreasureHuntStatus.Archived);

        using var response = await client.PostAsync($"{Address}/{Guid.NewGuid()}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Count(hunt => hunt.Status == TreasureHuntStatus.Archived).Should().Be(archivedCountBefore);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_archive_a_hunt(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();

        using var response = await client.PostAsync($"{Address}/{TreasureHuntSeed.RetiredOldTownHunt.Id}/archive", null);

        response.StatusCode.Should().Be(expected);
    }
}
