using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntAuthoring;

public sealed class TreasureHuntAuthoringCommandTests : BaseIntegrationTest
{
    private const string Address = "/api/games/treasure-hunts";
    private const string Png =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGN40CAAAAO0AXHtB2phAAAAAElFTkSuQmCC";
    private static readonly string[] QuestionTexts =
        ["Kako se zove gradska plaža?", "Koji most vodi ka Fruškoj gori?", "Koje ostrvo je na Dunavu?", "Šta se vidi sa keja?"];
    private static readonly string[] StartLatitudes = ["45.2441", "45.2461", "45.2481"];
    private static readonly string[] PointLatitudes = ["45.2445", "45.2465", "45.2485"];

    public TreasureHuntAuthoringCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_creates_a_hunt_that_is_saved_as_a_draft_with_its_quiz_and_all_location_challenges()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var form = CreateForm(3);

        using var response = await client.PostAsync(Address, form);

        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        var id = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<GamesDbContext>();
        var hunt = context.TreasureHunts.Single(item => item.Id == id);
        hunt.Status.Should().Be(TreasureHuntStatus.Draft);
        hunt.Name.Should().Be("Blago Dunava");
        hunt.Description.Should().Be("Prati tragove duž keja.");
        hunt.XpReward.Should().Be(500);
        hunt.Quiz.Questions.Select(question => question.Text).Should().Equal(QuestionTexts);
        hunt.Quiz.Location.Should().Be(new Location(45.2551, 19.8452));
        hunt.Quiz.RangeInMeters.Should().Be(120);
        var locationChallenges = hunt.LocationChallenges.OrderBy(challenge => challenge.OrderNumber).ToList();
        locationChallenges.Select(challenge => challenge.OrderNumber).Should().Equal(2, 3, 4);
        locationChallenges.Select(challenge => challenge.StartLatitude).Should().Equal(45.2441, 45.2461, 45.2481);
        locationChallenges.SelectMany(challenge => challenge.HiddenLocations).Select(point => point.ImageAddress)
            .Should().HaveCount(3).And.OnlyContain(address => address.StartsWith("/images/"));
    }

    [Fact]
    public async Task Rejected_hunt_with_too_few_challenges_leaves_no_trace_in_the_database()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var form = CreateForm(1);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var huntCountBefore = arrangeContext.TreasureHunts.Count();

        using var response = await client.PostAsync(Address, form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Count().Should().Be(huntCountBefore);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_create_a_hunt(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();
        using var form = CreateForm(2);

        using var response = await client.PostAsync(Address, form);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Administrator_edits_a_draft_and_its_new_content_is_saved()
    {
        var seeded = TreasureHuntSeed.DraftFortressHunt;
        var keptPoint = seeded.LocationChallenges[0].HiddenLocations[0];
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var form = CreateForm(2, keptPoint.PointId);

        using var response = await client.PutAsync($"{Address}/{seeded.Id}", form);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync());
        using var context = Factory.CreateContext<GamesDbContext>();
        var hunt = context.TreasureHunts.Single(item => item.Id == seeded.Id);
        hunt.Name.Should().Be("Blago Dunava");
        hunt.Description.Should().Be("Prati tragove duž keja.");
        hunt.XpReward.Should().Be(500);
        hunt.Quiz.Questions.Select(question => question.Text).Should().Equal(QuestionTexts);
        hunt.Quiz.Location.Should().Be(new Location(45.2551, 19.8452));
        hunt.Quiz.RangeInMeters.Should().Be(120);
        var locationChallenges = hunt.LocationChallenges.OrderBy(challenge => challenge.OrderNumber).ToList();
        locationChallenges.Select(challenge => challenge.OrderNumber).Should().Equal(2, 3);
        locationChallenges.Select(challenge => challenge.StartLatitude).Should().Equal(45.2441, 45.2461);
        locationChallenges[0].HiddenLocations.Should().ContainSingle()
            .Which.ImageAddress.Should().Be(keptPoint.ImageAddress);
        locationChallenges[1].HiddenLocations.Should().ContainSingle()
            .Which.ImageAddress.Should().StartWith("/images/").And.NotBe(keptPoint.ImageAddress);
    }

    [Fact]
    public async Task Editing_a_hunt_that_does_not_exist_is_rejected()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var form = CreateForm(2);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var huntCountBefore = arrangeContext.TreasureHunts.Count();

        using var response = await client.PutAsync($"{Address}/{Guid.NewGuid()}", form);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Count().Should().Be(huntCountBefore);
        context.TreasureHunts.Should().NotContain(hunt => hunt.Name == "Blago Dunava");
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_edit_a_hunt(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();
        using var form = CreateForm(2);

        using var response = await client.PutAsync($"{Address}/{TreasureHuntSeed.DraftFortressHunt.Id}", form);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Administrator_deletes_a_draft_and_the_hunt_no_longer_exists()
    {
        var huntId = TreasureHuntSeed.DraftFortressHunt.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.DeleteAsync($"{Address}/{huntId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Any(hunt => hunt.Id == huntId).Should().BeFalse();
    }

    [Fact]
    public async Task Deleting_a_hunt_that_does_not_exist_is_rejected()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var huntCountBefore = arrangeContext.TreasureHunts.Count();

        using var response = await client.DeleteAsync($"{Address}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHunts.Count().Should().Be(huntCountBefore);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_delete_a_hunt(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();

        using var response = await client.DeleteAsync($"{Address}/{TreasureHuntSeed.DraftFortressHunt.Id}");

        response.StatusCode.Should().Be(expected);
    }

    private static MultipartFormDataContent CreateForm(int locationChallengeCount, Guid? keptPointId = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("Blago Dunava"), "name" },
            { new StringContent("Prati tragove duž keja."), "description" },
            { new StringContent("500"), "xpReward" },
            { new StringContent("45.2551"), "quiz.latitude" },
            { new StringContent("19.8452"), "quiz.longitude" },
            { new StringContent("120"), "quiz.rangeInMeters" }
        };
        for (var question = 0; question < QuestionTexts.Length; question++)
        {
            form.Add(new StringContent(QuestionTexts[question]), $"quiz.questions[{question}].text");
            form.Add(new StringContent("Tačan odgovor"), $"quiz.questions[{question}].options[0].text");
            form.Add(new StringContent("true"), $"quiz.questions[{question}].options[0].isCorrect");
            form.Add(new StringContent("Netačan odgovor"), $"quiz.questions[{question}].options[1].text");
            form.Add(new StringContent("false"), $"quiz.questions[{question}].options[1].isCorrect");
        }

        for (var challenge = 0; challenge < locationChallengeCount; challenge++)
        {
            var prefix = $"locationChallenges[{challenge}]";
            form.Add(new StringContent(StartLatitudes[challenge]), $"{prefix}.startLatitude");
            form.Add(new StringContent("19.8508"), $"{prefix}.startLongitude");
            form.Add(new StringContent(PointLatitudes[challenge]), $"{prefix}.hiddenLocations[0].latitude");
            form.Add(new StringContent("19.8512"), $"{prefix}.hiddenLocations[0].longitude");
            if (challenge == 0 && keptPointId is not null)
            {
                form.Add(new StringContent(keptPointId.Value.ToString()), $"{prefix}.hiddenLocations[0].pointId");
                continue;
            }

            var photo = new ByteArrayContent(Convert.FromBase64String(Png));
            photo.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(photo, $"{prefix}.hiddenLocations[0].image", "trag.png");
        }

        return form;
    }
}
