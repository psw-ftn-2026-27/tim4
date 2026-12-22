using System.Net;
using System.Net.Http.Json;
using Exploration.Application.NarrationPlayback;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.NarrationPlayback;

public class NarrationPlaybackCommandTests : BaseIntegrationTest
{
    public NarrationPlaybackCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_listening_to_the_story_of_a_reached_key_point_stores_the_seconds_heard_with_the_active_take()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var narration = TourSeed.VineyardsStartStoryWithActiveTrimmedTake;

        var response = await client.PostAsJsonAsync(ListeningsUrl(execution.Id), new RecordListeningDto(narration.KeyPointId, 30));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(session => session.Id == execution.Id);
        var listened = stored.ListenedNarrations.Should().ContainSingle().Subject;
        listened.KeyPointId.Should().Be(narration.KeyPointId);
        listened.TakeId.Should().Be(narration.ActiveTakeId!.Value);
        listened.ListenedSeconds.Should().Be(30);
    }

    [Fact]
    public async Task Tourist_listening_in_a_session_stored_before_stories_could_be_heard_stores_the_listening()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var narration = TourSeed.VineyardsStartStoryWithActiveTrimmedTake;
        RemoveStoredListenedNarrationsOfExecution(execution.Id);

        var response = await client.PostAsJsonAsync(ListeningsUrl(execution.Id), new RecordListeningDto(narration.KeyPointId, 30));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(session => session.Id == execution.Id);
        stored.ListenedNarrations.Should().ContainSingle().Which.KeyPointId.Should().Be(narration.KeyPointId);
    }

    [Fact]
    public async Task Listening_cannot_be_recorded_without_signing_in()
    {
        var client = Factory.CreateClient();
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;

        var response = await client.PostAsJsonAsync(ListeningsUrl(execution.Id),
            new RecordListeningDto(TourSeed.VineyardsStartStoryWithActiveTrimmedTake.KeyPointId, 30));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_record_listening()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;

        var response = await client.PostAsJsonAsync(ListeningsUrl(execution.Id),
            new RecordListeningDto(TourSeed.VineyardsStartStoryWithActiveTrimmedTake.KeyPointId, 30));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_cannot_record_listening_in_another_tourists_session()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var othersExecution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;

        var response = await client.PostAsJsonAsync(ListeningsUrl(othersExecution.Id),
            new RecordListeningDto(TourSeed.VineyardsStartStoryWithActiveTrimmedTake.KeyPointId, 30));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Single(session => session.Id == othersExecution.Id).ListenedNarrations.Should().BeEmpty();
    }

    [Fact]
    public async Task Seconds_heard_longer_than_the_trimmed_part_of_the_active_take_are_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var narration = TourSeed.VineyardsStartStoryWithActiveTrimmedTake;
        var tooLong = narration.ActiveTake!.PlayedDurationInSeconds + 1;

        var response = await client.PostAsJsonAsync(ListeningsUrl(execution.Id), new RecordListeningDto(narration.KeyPointId, tooLong));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Single(session => session.Id == execution.Id).ListenedNarrations.Should().BeEmpty();
    }

    private static string ListeningsUrl(Guid executionId) => $"/api/exploration/tour-executions/{executionId}/narration-listenings";
}
