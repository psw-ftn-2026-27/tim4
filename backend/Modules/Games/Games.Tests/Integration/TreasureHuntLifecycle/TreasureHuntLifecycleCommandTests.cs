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
    public async Task Administrator_archives_a_retired_hunt_without_attempts_in_progress_and_it_is_stored_as_archived()
    {
        var huntId = TreasureHuntSeed.RetiredOldTownHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync($"{Address}/{huntId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Single(hunt => hunt.Id == huntId).Status.Should().Be(TreasureHuntStatus.Archived);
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
