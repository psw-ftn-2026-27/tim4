using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Exploration.Application.NarrationAuthoring;
using Exploration.Application.TourAuthoring;
using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.NarrationAuthoring;

public class NarrationAuthoringCommandTests : BaseIntegrationTest
{
    private static readonly byte[] WebmAudio = [0x1A, 0x45, 0xDF, 0xA3, 0x9F, 0x42, 0x86, 0x81, 0x01, 0x42];
    private static readonly byte[] TextFile = "ovo nije zvuk"u8.ToArray();
    private static readonly GenerateNarrationTakeDto ValidGeneration = new("Ovde je nekada bila pijaca.", "sr-zenski", 1);

    public NarrationAuthoringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_records_the_first_take_of_a_key_points_story()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];
        using var form = CreateForm(WebmAudio);

        var response = await client.PostAsync(TakesUrl(tour.Id, keyPoint.Id), form);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.KeyPointNarrations.Single(narration => narration.KeyPointId == keyPoint.Id);
        stored.Takes.Should().ContainSingle();
        stored.Takes[0].Source.Should().Be(NarrationSource.Recorded);
        stored.Takes[0].Audio.Address.Should().EndWith(".webm");
    }

    [Fact]
    public async Task Take_cannot_be_added_without_signing_in()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithKeyPoints;
        using var form = CreateForm(WebmAudio);

        var response = await client.PostAsync(TakesUrl(tour.Id, tour.KeyPoints[1].Id), form);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_add_a_take()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithKeyPoints;
        using var form = CreateForm(WebmAudio);

        var response = await client.PostAsync(TakesUrl(tour.Id, tour.KeyPoints[1].Id), form);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_cannot_add_a_take_to_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];
        using var form = CreateForm(WebmAudio);

        var response = await client.PostAsync(TakesUrl(tour.Id, keyPoint.Id), form);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Any(narration => narration.KeyPointId == keyPoint.Id).Should().BeFalse();
    }

    [Fact]
    public async Task File_that_is_not_audio_is_not_accepted_as_a_take()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];
        using var form = CreateForm(TextFile);

        var response = await client.PostAsync(TakesUrl(tour.Id, keyPoint.Id), form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Any(narration => narration.KeyPointId == keyPoint.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Author_generates_a_take_from_the_story_text_with_the_chosen_voice_and_speed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];

        var response = await client.PostAsJsonAsync(GeneratedTakesUrl(tour.Id, keyPoint.Id),
            new GenerateNarrationTakeDto("Ovde je nekada bila pijaca na kojoj se prodavalo cveće.", "sr-muski", 1.5));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var take = assertContext.KeyPointNarrations.Single(narration => narration.KeyPointId == keyPoint.Id)
            .Takes.Should().ContainSingle().Subject;
        take.Source.Should().Be(NarrationSource.Generated);
        take.Voice.Should().Be(new VoiceSettings("sr-muski", 1.5));
        take.Transcript.Text.Should().Be("Ovde je nekada bila pijaca na kojoj se prodavalo cveće.");
        take.Audio.DurationInSeconds.Should().BePositive();
    }

    [Fact]
    public async Task Take_cannot_be_generated_without_signing_in()
    {
        var client = Factory.CreateClient();
        var tour = TourSeed.DraftWithKeyPoints;

        var response = await client.PostAsJsonAsync(GeneratedTakesUrl(tour.Id, tour.KeyPoints[1].Id), ValidGeneration);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_generate_a_take()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = TourSeed.DraftWithKeyPoints;

        var response = await client.PostAsJsonAsync(GeneratedTakesUrl(tour.Id, tour.KeyPoints[1].Id), ValidGeneration);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_cannot_generate_a_take_for_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];

        var response = await client.PostAsJsonAsync(GeneratedTakesUrl(tour.Id, keyPoint.Id), ValidGeneration);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Any(narration => narration.KeyPointId == keyPoint.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Take_is_not_generated_with_a_voice_the_platform_does_not_have()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        var keyPoint = tour.KeyPoints[1];

        var response = await client.PostAsJsonAsync(GeneratedTakesUrl(tour.Id, keyPoint.Id),
            ValidGeneration with { Voice = "sr-RS-Sophie" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Any(narration => narration.KeyPointId == keyPoint.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Take_is_not_generated_for_a_published_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var narration = TourSeed.VineyardsCellarStoryWithActiveGeneratedTake;

        var response = await client.PostAsJsonAsync(GeneratedTakesUrl(narration.TourId, narration.KeyPointId), ValidGeneration);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Single(stored => stored.Id == narration.Id).Takes.Should().HaveCount(narration.Takes.Count);
    }

    [Fact]
    public async Task Chosen_take_becomes_the_one_tourists_hear()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;
        var take = narration.Takes[1];

        var response = await client.PutAsync(
            $"/api/exploration/tours/{narration.TourId}/key-points/{narration.KeyPointId}/narration/active-take/{take.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Single(stored => stored.Id == narration.Id).ActiveTakeId.Should().Be(take.Id);
    }

    [Fact]
    public async Task Removed_take_is_no_longer_part_of_the_story()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;
        var take = narration.Takes[0];

        var response = await client.DeleteAsync($"{TakesUrl(narration.TourId, narration.KeyPointId)}/{take.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.KeyPointNarrations.Single(storedNarration => storedNarration.Id == narration.Id);
        stored.Takes.Should().HaveCount(narration.Takes.Count - 1);
        stored.Takes.Should().NotContain(storedTake => storedTake.Id == take.Id);
    }

    [Fact]
    public async Task Author_trims_a_take_so_tourists_hear_only_the_chosen_part()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;
        var take = narration.Takes[0];

        var response = await client.PutAsJsonAsync(TrimUrl(narration, take.Id), new TrimNarrationTakeDto(2.5, 70));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.KeyPointNarrations.Single(storedNarration => storedNarration.Id == narration.Id);
        stored.GetTake(take.Id).Trim.Should().Be(new AudioTrim(2.5, 70));
    }

    [Fact]
    public async Task Take_cannot_be_trimmed_without_signing_in()
    {
        var client = Factory.CreateClient();
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;

        var response = await client.PutAsJsonAsync(TrimUrl(narration, narration.Takes[0].Id), new TrimNarrationTakeDto(2.5, 70));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_trim_a_take()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;

        var response = await client.PutAsJsonAsync(TrimUrl(narration, narration.Takes[0].Id), new TrimNarrationTakeDto(2.5, 70));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_cannot_trim_a_take_in_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;
        var take = narration.Takes[0];

        var response = await client.PutAsJsonAsync(TrimUrl(narration, take.Id), new TrimNarrationTakeDto(2.5, 70));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Single(stored => stored.Id == narration.Id).GetTake(take.Id).Trim.Should().BeNull();
    }

    [Fact]
    public async Task Trim_that_ends_after_the_recording_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;
        var take = narration.Takes[0];

        var response = await client.PutAsJsonAsync(TrimUrl(narration, take.Id),
            new TrimNarrationTakeDto(2.5, take.Audio.DurationInSeconds + 1));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Single(stored => stored.Id == narration.Id).GetTake(take.Id).Trim.Should().BeNull();
    }

    [Fact]
    public async Task Take_without_its_trim_plays_the_whole_recording_again()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;
        var take = narration.Takes[1];

        var response = await client.DeleteAsync(TrimUrl(narration, take.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Single(stored => stored.Id == narration.Id).GetTake(take.Id).Trim.Should().BeNull();
    }

    [Fact]
    public async Task Trim_cannot_be_removed_without_signing_in()
    {
        var client = Factory.CreateClient();
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;

        var response = await client.DeleteAsync(TrimUrl(narration, narration.Takes[1].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_remove_a_trim()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;

        var response = await client.DeleteAsync(TrimUrl(narration, narration.Takes[1].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_cannot_remove_the_trim_of_a_take_in_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;
        var take = narration.Takes[1];

        var response = await client.DeleteAsync(TrimUrl(narration, take.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.KeyPointNarrations.Single(stored => stored.Id == narration.Id).GetTake(take.Id).Trim.Should().Be(take.Trim);
    }

    [Fact]
    public async Task Trim_of_a_take_that_is_not_in_the_story_cannot_be_removed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;

        var response = await client.DeleteAsync(TrimUrl(narration, Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tour_whose_story_has_no_chosen_take_stays_a_draft()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishableLimanWithUnchosenStory;

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/publish",
            new PublishTourDto(TourPricingType.Free, null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(stored => stored.Id == tour.Id).Status.Should().Be(TourStatus.Draft);
    }

    private static string TakesUrl(Guid tourId, Guid keyPointId) =>
        $"/api/exploration/tours/{tourId}/key-points/{keyPointId}/narration/takes";

    private static string TrimUrl(KeyPointNarration narration, Guid takeId) =>
        $"{TakesUrl(narration.TourId, narration.KeyPointId)}/{takeId}/trim";

    private static string GeneratedTakesUrl(Guid tourId, Guid keyPointId) =>
        $"/api/exploration/tours/{tourId}/key-points/{keyPointId}/narration/generated-takes";

    private static MultipartFormDataContent CreateForm(byte[] audio)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("true"), "isRecorded" },
            { new StringContent(42.5.ToString(CultureInfo.InvariantCulture)), "durationInSeconds" },
            { new StringContent("Ovde je nekada bila pijaca."), "transcript" }
        };
        var file = new ByteArrayContent(audio);
        file.Headers.ContentType = new MediaTypeHeaderValue("audio/webm");
        form.Add(file, "audio", "prica.webm");
        return form;
    }
}
