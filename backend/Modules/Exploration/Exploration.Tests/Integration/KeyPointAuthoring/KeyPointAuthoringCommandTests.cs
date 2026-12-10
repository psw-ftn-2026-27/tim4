using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Exploration.Application.KeyPointAuthoring;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.KeyPointAuthoring;

public class KeyPointAuthoringCommandTests : BaseIntegrationTest
{
    private static readonly SaveKeyPointDetailDto Detail = new("Spomenik Miletiću", "Spomenik je delo Ivana Meštrovića.", 10, 20, 30, 40);
    private static readonly byte[] PngImage = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];

    public KeyPointAuthoringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_adds_a_key_point_with_an_image_to_the_end_of_a_draft_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        using var form = CreateForm("Petrovaradinska tvrđava", 3.2, PngImage);

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points", form);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id);
        stored.KeyPoints.Should().HaveCount(tour.KeyPoints.Count + 1);
        stored.KeyPoints[^1].Name.Should().Be("Petrovaradinska tvrđava");
        stored.KeyPoints[^1].ImageAddress.Should().StartWith("/images/");
        stored.LengthInKm.Should().Be(3.2);
    }

    [Fact]
    public async Task Author_cannot_add_a_key_point_without_an_image()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        using var form = CreateForm("Petrovaradinska tvrđava", 3.2, null);

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints.Should().HaveCount(tour.KeyPoints.Count);
    }

    [Fact]
    public async Task Author_cannot_add_a_key_point_to_a_published_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedVineyards;
        using var form = CreateForm("Podrum", 1.0, PngImage);

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints.Should().HaveCount(tour.KeyPoints.Count);
    }

    [Fact]
    public async Task Explorer_cannot_add_a_key_point_to_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        using var form = CreateForm("Tuđa tačka", 3.2, PngImage);

        var response = await client.PostAsync($"/api/exploration/tours/{tour.Id}/key-points", form);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints.Should().HaveCount(tour.KeyPoints.Count);
    }

    [Fact]
    public async Task Anonymous_user_cannot_add_a_key_point()
    {
        var client = Factory.CreateClient();
        using var form = CreateForm("Petrovaradinska tvrđava", 3.2, PngImage);

        var response = await client.PostAsync($"/api/exploration/tours/{TourSeed.DraftWithKeyPoints.Id}/key-points", form);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_add_a_key_point()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var form = CreateForm("Petrovaradinska tvrđava", 3.2, PngImage);

        var response = await client.PostAsync($"/api/exploration/tours/{TourSeed.DraftWithKeyPoints.Id}/key-points", form);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_updates_a_key_point_and_keeps_its_image_when_no_new_image_is_sent()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[0];
        using var form = CreateForm("Glavna železnička stanica", 2.1, null);

        var response = await client.PutAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}", form);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id);
        stored.KeyPoints[0].Id.Should().Be(keyPoint.Id);
        stored.KeyPoints[0].Name.Should().Be("Glavna železnička stanica");
        stored.KeyPoints[0].ImageAddress.Should().Be(keyPoint.ImageAddress);
        stored.LengthInKm.Should().Be(2.1);
    }

    [Fact]
    public async Task Author_removes_a_key_point_from_a_draft_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}?tourLengthInKm=0");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id);
        stored.KeyPoints.Should().NotContain(point => point.Id == keyPoint.Id);
        stored.LengthInKm.Should().Be(0);
    }

    [Fact]
    public async Task Author_adds_a_detail_to_a_key_point_of_their_draft_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[1].Details;
        stored.Should().HaveCount(keyPoint.Details.Count + 1);
        stored[^1].Name.Should().Be("Spomenik Miletiću");
        stored[^1].Story.Should().Be("Spomenik je delo Ivana Meštrovića.");
        stored[^1].Frame.Should().Be(new DetailFrame(10, 20, 30, 40));
    }

    [Fact]
    public async Task Author_adds_the_first_detail_to_a_key_point_stored_before_details_existed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];
        RemoveStoredDetailsOfKeyPoints(tour.Id);

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[1].Details;
        stored.Should().ContainSingle().Which.Name.Should().Be("Spomenik Miletiću");
    }

    [Fact]
    public async Task Explorer_cannot_add_a_detail_to_a_key_point_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[1].Details.Should().HaveCount(keyPoint.Details.Count);
    }

    [Fact]
    public async Task Author_moves_a_detail_and_changes_its_name_and_story()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];
        var detail = keyPoint.Details[1];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details/{detail.Id}", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0].Details;
        stored.Should().HaveCount(keyPoint.Details.Count);
        stored[1].Id.Should().Be(detail.Id);
        stored[1].Name.Should().Be("Spomenik Miletiću");
        stored[1].Story.Should().Be("Spomenik je delo Ivana Meštrovića.");
        stored[1].Frame.Should().Be(new DetailFrame(10, 20, 30, 40));
    }

    [Fact]
    public async Task Author_removes_a_detail_and_the_others_keep_their_order()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];
        var removed = keyPoint.Details[1];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details/{removed.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0].Details;
        stored.Select(detail => detail.Id).Should().Equal(
            keyPoint.Details.Where(detail => detail.Id != removed.Id).Select(detail => detail.Id));
    }

    [Fact]
    public async Task Key_point_with_five_details_does_not_take_a_sixth()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0].Details.Should().HaveCount(keyPoint.Details.Count);
    }

    [Fact]
    public async Task Anonymous_user_cannot_add_a_detail()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithKeyPoints;

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{tour.KeyPoints[1].Id}/details", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_add_a_detail()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithKeyPoints;

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{tour.KeyPoints[1].Id}/details", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_detail()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details/{keyPoint.Details[0].Id}", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_a_detail()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details/{keyPoint.Details[0].Id}", Detail);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_detail()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details/{keyPoint.Details[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_remove_a_detail()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/details/{keyPoint.Details[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_binds_an_active_challenge_near_a_key_point_of_their_draft_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftNearLocationChallenge;
        var keyPoint = tour.KeyPoints[0];
        var request = new AttachChallengeDto(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id);

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/challenge", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0].Challenge;
        stored.Should().Be(new KeyPointChallenge(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id));
    }

    [Fact]
    public async Task Author_removes_the_challenge_bound_to_a_key_point_of_their_draft_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithBoundLocationChallenge;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/challenge");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0].Challenge.Should().BeNull();
    }

    [Fact]
    public async Task Challenge_that_games_does_not_report_as_active_near_the_key_point_is_not_bound()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftNearLocationChallenge;
        var keyPoint = tour.KeyPoints[0];
        var request = new AttachChallengeDto(ChallengeKind.Quiz, QuizSeed.RetiredOldTownQuiz.Id);

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{keyPoint.Id}/challenge", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(t => t.Id == tour.Id).KeyPoints[0].Challenge.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_bind_a_challenge()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftNearLocationChallenge;
        var request = new AttachChallengeDto(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id);

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{tour.KeyPoints[0].Id}/challenge", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_bind_a_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftNearLocationChallenge;
        var request = new AttachChallengeDto(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id);

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/key-points/{tour.KeyPoints[0].Id}/challenge", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_challenge()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithBoundLocationChallenge;

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{tour.KeyPoints[0].Id}/challenge");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_remove_a_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithBoundLocationChallenge;

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/key-points/{tour.KeyPoints[0].Id}/challenge");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static MultipartFormDataContent CreateForm(string name, double tourLengthInKm, byte[]? image)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(name), "name" },
            { new StringContent("Opis ključne tačke."), "description" },
            { new StringContent("Tajna tačke."), "secret" },
            { new StringContent(45.2517.ToString(CultureInfo.InvariantCulture)), "latitude" },
            { new StringContent(19.8618.ToString(CultureInfo.InvariantCulture)), "longitude" },
            { new StringContent("true"), "isVisibleWithoutPurchase" },
            { new StringContent(tourLengthInKm.ToString(CultureInfo.InvariantCulture)), "tourLengthInKm" }
        };
        if (image is not null)
        {
            var file = new ByteArrayContent(image);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(file, "image", "tacka.png");
        }
        return form;
    }
}
