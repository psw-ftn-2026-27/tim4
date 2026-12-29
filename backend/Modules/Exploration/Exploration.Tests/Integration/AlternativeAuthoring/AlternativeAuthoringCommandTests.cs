using System.Net;
using System.Net.Http.Json;
using Exploration.Application.AlternativeAuthoring;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.AlternativeAuthoring;

public class AlternativeAuthoringCommandTests : BaseIntegrationTest
{
    private static readonly SaveAlternativeDto Alternative = new("Dunavski park", 45.2556, 19.8494, "U jezercetu žive labudovi.");

    public AlternativeAuthoringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_adds_an_alternative_to_the_end_of_the_list()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Should().HaveCount(keyPoint.Alternatives.Count + 1);
        stored.Alternatives[^1].Name.Should().Be("Dunavski park");
        stored.Alternatives[^1].Location.Should().Be(new Location(45.2556, 19.8494));
        stored.Alternatives[^1].Story.Should().Be("U jezercetu žive labudovi.");
    }

    [Fact]
    public async Task Author_adds_the_first_alternative_to_a_key_point_stored_before_alternatives_existed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];
        RemoveStoredAvailabilityMarksAndAlternativesOfKeyPoints(tour.Id);

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Should().ContainSingle().Which.Name.Should().Be("Dunavski park");
    }

    [Fact]
    public async Task Alternative_without_a_story_is_not_added()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives", Alternative with { Story = " " });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Should().HaveCount(keyPoint.Alternatives.Count);
    }

    [Fact]
    public async Task Explorer_cannot_add_an_alternative_to_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Should().HaveCount(keyPoint.Alternatives.Count);
    }

    [Fact]
    public async Task Author_changes_an_alternative_and_its_conditions_stay()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Select(alternative => alternative.Id).Should().Equal(keyPoint.Alternatives.Select(alternative => alternative.Id));
        stored.Alternatives[0].Name.Should().Be("Dunavski park");
        stored.Alternatives[0].Location.Should().Be(new Location(45.2556, 19.8494));
        stored.Alternatives[0].Story.Should().Be("U jezercetu žive labudovi.");
        stored.Alternatives[0].Availability.Seasons.Should().Equal(keyPoint.Alternatives[0].Availability.Seasons);
    }

    [Fact]
    public async Task Author_moves_an_alternative_to_another_place_with_its_conditions()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}/position", new MoveAlternativeDto(3));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Select(alternative => alternative.Id).Should().Equal(
            keyPoint.Alternatives[1].Id, keyPoint.Alternatives[2].Id, keyPoint.Alternatives[0].Id);
        stored.Alternatives[2].Name.Should().Be(keyPoint.Alternatives[0].Name);
        stored.Alternatives[2].Location.Should().Be(keyPoint.Alternatives[0].Location);
        stored.Alternatives[2].Availability.Seasons.Should().Equal(keyPoint.Alternatives[0].Availability.Seasons);
    }

    [Fact]
    public async Task Author_removes_an_alternative_and_the_others_keep_their_order()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Select(alternative => alternative.Id).Should().Equal(
            keyPoint.Alternatives[1].Id, keyPoint.Alternatives[2].Id);
    }

    [Fact]
    public async Task Explorer_cannot_change_an_alternative_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives[0].Name.Should().Be(keyPoint.Alternatives[0].Name);
    }

    [Fact]
    public async Task Explorer_cannot_move_an_alternative_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}/position", new MoveAlternativeDto(3));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Select(alternative => alternative.Id).Should().Equal(keyPoint.Alternatives.Select(alternative => alternative.Id));
    }

    [Fact]
    public async Task Explorer_cannot_remove_an_alternative_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives.Select(alternative => alternative.Id).Should().Equal(keyPoint.Alternatives.Select(alternative => alternative.Id));
    }

    [Fact]
    public async Task Anonymous_user_cannot_add_an_alternative()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_add_an_alternative()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_an_alternative()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_an_alternative()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}", Alternative);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_move_an_alternative()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}/position", new MoveAlternativeDto(3));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_move_an_alternative()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}/position", new MoveAlternativeDto(3));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_an_alternative()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_remove_an_alternative()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
