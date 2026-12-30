using System.Net;
using System.Net.Http.Json;
using Exploration.Application.AvailabilityAuthoring;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.AvailabilityAuthoring;

public class AvailabilityAuthoringCommandTests : BaseIntegrationTest
{
    private static readonly AvailabilityDto Conditions = new(
        [new SeasonDto(5, 1, 8, 31), new SeasonDto(12, 1, 1, 31)],
        [new OpeningHoursDto(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 30))],
        true);

    public AvailabilityAuthoringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_replaces_the_conditions_of_a_key_point()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Availability.Seasons.Should().Equal(new Season(5, 1, 8, 31), new Season(12, 1, 1, 31));
        stored.Availability.OpeningHours.Should().Equal(new OpeningHours(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 30)));
        stored.Availability.IsTemporarilyClosed.Should().BeTrue();
    }

    [Fact]
    public async Task Author_enters_the_first_conditions_of_a_key_point_stored_before_availability_existed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];
        RemoveStoredAvailabilityMarksAndAlternativesOfKeyPoints(tour.Id);

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Availability.Seasons.Should().Equal(new Season(5, 1, 8, 31), new Season(12, 1, 1, 31));
        stored.Availability.OpeningHours.Should().Equal(new OpeningHours(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 30)));
        stored.Availability.IsTemporarilyClosed.Should().BeTrue();
    }

    [Fact]
    public async Task Conditions_with_opening_hours_that_start_and_end_at_the_same_time_are_not_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];
        var invalid = Conditions with { OpeningHours = [new OpeningHoursDto(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(9, 0))] };

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/availability", invalid);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Availability.Seasons.Should().Equal(keyPoint.Availability.Seasons);
        stored.Availability.OpeningHours.Should().Equal(keyPoint.Availability.OpeningHours);
    }

    [Fact]
    public async Task Explorer_cannot_change_the_conditions_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Availability.Seasons.Should().Equal(keyPoint.Availability.Seasons);
        stored.Availability.OpeningHours.Should().Equal(keyPoint.Availability.OpeningHours);
        stored.Availability.IsTemporarilyClosed.Should().Be(keyPoint.Availability.IsTemporarilyClosed);
    }

    [Fact]
    public async Task Author_replaces_the_conditions_of_an_alternative()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives[0].Availability.Seasons.Should().Equal(new Season(5, 1, 8, 31), new Season(12, 1, 1, 31));
        stored.Alternatives[0].Availability.OpeningHours.Should().Equal(new OpeningHours(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 30)));
        stored.Alternatives[0].Availability.IsTemporarilyClosed.Should().BeTrue();
    }

    [Fact]
    public async Task Author_closes_a_place_of_their_published_tour_until_further_notice()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedKarlovciWithAlternative;

        var response = await client.PostAsync(CloseUrl(tour, tour.KeyPoints[1].Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[1];
        stored.Availability.IsTemporarilyClosed.Should().BeTrue();
        stored.Availability.Seasons.Should().Equal(tour.KeyPoints[1].Availability.Seasons);
    }

    [Fact]
    public async Task Explorer_cannot_close_a_place_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedKarlovciWithAlternative;

        var response = await client.PostAsync(CloseUrl(tour, tour.KeyPoints[1].Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[1].Availability.IsTemporarilyClosed.Should().BeFalse();
    }

    [Fact]
    public async Task Place_that_is_not_in_the_tour_cannot_be_closed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedKarlovciWithAlternative;

        var response = await client.PostAsync(CloseUrl(tour, Guid.NewGuid()), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints.Should().OnlyContain(keyPoint => !keyPoint.Availability.IsTemporarilyClosed);
    }

    [Fact]
    public async Task Anonymous_user_cannot_close_a_place()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.PublishedKarlovciWithAlternative;

        var response = await client.PostAsync(CloseUrl(tour, tour.KeyPoints[1].Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_close_a_place()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.PublishedKarlovciWithAlternative;

        var response = await client.PostAsync(CloseUrl(tour, tour.KeyPoints[1].Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_marks_a_key_point_as_secondary()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-secondary", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.IsSecondary.Should().BeTrue();
    }

    [Fact]
    public async Task Author_marks_a_key_point_stored_before_marks_existed_as_secondary()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];
        RemoveStoredAvailabilityMarksAndAlternativesOfKeyPoints(tour.Id);

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-secondary", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.IsSecondary.Should().BeTrue();
    }

    [Fact]
    public async Task Author_marks_a_secondary_key_point_as_essential()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[1];

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-essential", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[1];
        stored.IsSecondary.Should().BeFalse();
    }

    [Fact]
    public async Task Explorer_cannot_change_the_conditions_of_an_alternative_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.Alternatives[0].Availability.Seasons.Should().Equal(keyPoint.Alternatives[0].Availability.Seasons);
        stored.Alternatives[0].Availability.IsTemporarilyClosed.Should().BeFalse();
    }

    [Fact]
    public async Task Explorer_cannot_mark_a_key_point_of_another_authors_tour_as_secondary()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-secondary", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0];
        stored.IsSecondary.Should().BeFalse();
    }

    [Fact]
    public async Task Explorer_cannot_mark_a_key_point_of_another_authors_tour_as_essential()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[1];

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-essential", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[1];
        stored.IsSecondary.Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_the_conditions_of_a_key_point()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_the_conditions_of_a_key_point()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_the_conditions_of_an_alternative()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_the_conditions_of_an_alternative()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/alternatives/{keyPoint.Alternatives[0].Id}/availability", Conditions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_a_key_point_as_secondary()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-secondary", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_mark_a_key_point_as_secondary()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-secondary", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_a_key_point_as_essential()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-essential", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_mark_a_key_point_as_essential()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/mark-as-essential", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string CloseUrl(Tour tour, Guid placeId) =>
        $"/api/exploration/tours/{tour.Id}/places/{placeId}/close-temporarily";
}
