using System.Net;
using System.Net.Http.Json;
using Exploration.Application.NarrationPlayback;
using Exploration.Domain.TourExecutions;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.NarrationPlayback;

public class NarrationPlaybackQueryTests : BaseIntegrationTest
{
    public NarrationPlaybackQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_sees_the_stories_of_the_session_in_tour_order_with_their_status()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var tour = TourSeed.PublishedVineyardsByBicycleEasy;

        var response = await client.GetAsync(NarrationsUrl(execution.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<ExecutionNarrationDto>>(JsonOptions);
        body!.Select(story => story.KeyPointId).Should().Equal(tour.KeyPoints.Select(keyPoint => keyPoint.Id));
        body!.Select(story => story.Status).Should().Equal(NarrationStatus.NotListened, NarrationStatus.Unreached, NarrationStatus.NoStory);
    }

    [Fact]
    public async Task Only_the_story_of_a_reached_key_point_gives_out_its_audio_and_text()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var reachedTake = TourSeed.VineyardsStartStoryWithActiveTrimmedTake.ActiveTake!;
        var unreached = TourSeed.VineyardsCellarStoryWithActiveGeneratedTake;

        var body = await client.GetFromJsonAsync<List<ExecutionNarrationDto>>(NarrationsUrl(execution.Id), JsonOptions);

        body!.Single(story => story.KeyPointId == TourSeed.VineyardsStartStoryWithActiveTrimmedTake.KeyPointId).Story
            .Should().Be(new PlayableNarrationDto(reachedTake.Audio.Address, reachedTake.PlayedDurationInSeconds,
                reachedTake.Trim!.StartInSeconds, reachedTake.Trim.EndInSeconds, reachedTake.Transcript.Text));
        body!.Single(story => story.KeyPointId == unreached.KeyPointId).Story.Should().BeNull();
    }

    [Fact]
    public async Task Tourist_cannot_see_the_stories_of_another_tourists_session()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var othersExecution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;

        var response = await client.GetAsync(NarrationsUrl(othersExecution.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static string NarrationsUrl(Guid executionId) => $"/api/exploration/tour-executions/{executionId}/narrations";
}
