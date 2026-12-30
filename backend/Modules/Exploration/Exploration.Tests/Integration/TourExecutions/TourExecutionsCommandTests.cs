using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourExecutions;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecutions;

public class TourExecutionsCommandTests : BaseIntegrationTest
{
    // An offset the server is unlikely to run in, so a plan in the server's time zone would be noticed.
    private static readonly TimeSpan LocalOffset = TimeSpan.FromHours(9);

    public TourExecutionsCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_who_bought_a_tour_starts_it_and_a_session_in_progress_is_stored_with_its_start_time_and_location()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedMonasteries;
        var startedAfter = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions", StartOf(tour.Id, 45.12, 19.94));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(execution => execution.TouristId == WellKnownUsers.SecondExplorer
            && execution.Status == TourExecutionStatus.InProgress);
        stored.TourId.Should().Be(tour.Id);
        stored.Status.Should().Be(TourExecutionStatus.InProgress);
        stored.StartLocation.Should().Be(new Location(45.12, 19.94));
        stored.StartedAt.Should().BeOnOrAfter(startedAfter);
    }

    [Fact]
    public async Task Confirmed_plan_is_stored_with_the_new_session()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedMonasteries;
        var plannedAfter = DateTime.UtcNow + LocalOffset;

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions", StartOf(tour.Id, 45.12, 19.94));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(execution => execution.TouristId == WellKnownUsers.SecondExplorer
            && execution.Status == TourExecutionStatus.InProgress);
        stored.Plan!.Transport.Should().Be(TransportMode.Car);
        stored.Plan.PlannedAt.Should().BeCloseTo(plannedAfter, TimeSpan.FromMinutes(1));
        stored.Plan.Stops.Select(stop => stop.KeyPointId).Should().Equal(tour.KeyPoints.Select(keyPoint => keyPoint.Id));
        stored.Plan.Stops[1].Arrival.Should().BeCloseTo(stored.Plan.PlannedAt.AddMinutes(45), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Report_the_tourist_decided_to_ignore_before_setting_out_is_remembered_as_declined()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedMonasteries;
        var reportedPlaceId = tour.KeyPoints[0].Id;

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions",
            StartOf(tour.Id, 45.12, 19.94) with { KeptPlaceIds = [reportedPlaceId] });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(execution => execution.TouristId == WellKnownUsers.SecondExplorer
            && execution.Status == TourExecutionStatus.InProgress);
        stored.DeclinedChanges.Should().ContainSingle().Which.PlaceId.Should().Be(reportedPlaceId);
    }

    // Only the first monastery is reported today.
    [Fact]
    public async Task Omitted_place_that_nobody_reported_stays_in_the_plan()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedMonasteries;

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions",
            StartOf(tour.Id, 45.12, 19.94) with { OmittedPlaceIds = [tour.KeyPoints[1].Id] });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(execution => execution.TouristId == WellKnownUsers.SecondExplorer
            && execution.Status == TourExecutionStatus.InProgress);
        stored.Plan!.Stops[1].Outcome.Should().Be(PlannedStopOutcome.Kept);
        stored.ClosedPlaces.Should().BeEmpty();
    }

    // The tour has two monasteries, so without the reported one there is no path left.
    [Fact]
    public async Task Tour_left_with_one_place_after_a_reported_one_is_omitted_cannot_be_started_and_no_session_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedMonasteries;

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions",
            StartOf(tour.Id, 45.12, 19.94) with { OmittedPlaceIds = [tour.KeyPoints[0].Id] });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Any(execution => execution.TouristId == WellKnownUsers.SecondExplorer
            && execution.Status == TourExecutionStatus.InProgress).Should().BeFalse();
    }

    [Fact]
    public async Task Tourist_who_has_not_bought_a_tour_cannot_start_it_and_no_session_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions", StartOf(TourSeed.PublishedVineyards.Id, 45.2, 19.93));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore);
    }

    [Fact]
    public async Task Starting_a_tour_the_tourist_already_completed_stores_a_new_session_and_keeps_the_completed_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var completed = TourExecutionSeed.SecondExplorersMonasteriesCompleted;
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions", StartOf(completed.TourId, 45.12, 19.94));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore + 1);
        var started = assertContext.TourExecutions.Single(execution => execution.TouristId == WellKnownUsers.SecondExplorer
            && execution.Status == TourExecutionStatus.InProgress);
        started.TourId.Should().Be(completed.TourId);
        started.ReachedKeyPoints.Should().BeEmpty();
        var stored = assertContext.TourExecutions.Single(execution => execution.Id == completed.Id);
        stored.Status.Should().Be(TourExecutionStatus.Completed);
        stored.ReachedKeyPoints.Should().HaveCount(completed.ReachedKeyPointCount);
    }

    [Fact]
    public async Task Starting_a_tour_whose_session_is_in_progress_continues_it_and_stores_no_new_session()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var inProgress = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions", StartOf(inProgress.TourId, 45.21, 19.94));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore);
        var stored = assertContext.TourExecutions.Single(execution => execution.Id == inProgress.Id);
        stored.Status.Should().Be(TourExecutionStatus.InProgress);
        stored.LastActivityAt.Should().BeAfter(inProgress.LastActivityAt);
    }

    [Fact]
    public async Task Tourist_cannot_start_a_tour_that_does_not_exist_and_no_session_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions", StartOf(Guid.NewGuid(), 45.12, 19.94));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_start_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions", StartOf(TourSeed.PublishedMonasteries.Id, 45.12, 19.94));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_start_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions", StartOf(TourSeed.PublishedMonasteries.Id, 45.12, 19.94));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_who_arrives_at_the_next_key_point_reaches_it_and_it_is_stored_with_the_time_it_was_reached()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var nextKeyPoint = TourSeed.PublishedVineyardsByBicycleEasy.KeyPoints[1];
        var checkedAfter = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions/active/position-checks",
            new CheckPositionDto(nextKeyPoint.Location.Latitude, nextKeyPoint.Location.Longitude));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PositionCheckResultDto>(JsonOptions);
        result!.Outcome.Should().Be(PositionCheckOutcome.ReachedKeyPoint);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.ReachedKeyPoints.Should().ContainSingle(reached => reached.KeyPointId == nextKeyPoint.Id)
            .Which.ReachedAt.Should().BeOnOrAfter(checkedAfter);
    }

    [Fact]
    public async Task Tourist_who_is_not_near_the_next_key_point_has_the_position_stored_in_the_walked_path()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var checkedAfter = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions/active/position-checks", new CheckPositionDto(44.8, 20.4));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        var walked = stored.WalkedPositions.Should().ContainSingle().Which;
        walked.Location.Should().Be(new Location(44.8, 20.4));
        walked.RecordedAt.Should().BeOnOrAfter(checkedAfter);
    }

    [Fact]
    public async Task Position_is_stored_in_a_session_stored_before_the_walked_path_was_recorded()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        RemoveStoredWalkedPositionsOfExecution(execution.Id);

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions/active/position-checks", new CheckPositionDto(44.8, 20.4));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.WalkedPositions.Should().ContainSingle();
    }

    [Fact]
    public async Task Tourist_without_a_tour_in_progress_cannot_check_their_position_and_no_session_changes()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count(execution => execution.TouristId == WellKnownUsers.SecondExplorer);

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions/active/position-checks", new CheckPositionDto(45.121, 19.944));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count(execution => execution.TouristId == WellKnownUsers.SecondExplorer).Should().Be(executionCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_check_a_position()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions/active/position-checks", new CheckPositionDto(45.199, 19.93));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_a_position()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions/active/position-checks", new CheckPositionDto(45.199, 19.93));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_abandons_the_tour_in_progress_and_the_stored_session_is_abandoned_with_its_time_and_the_same_reached_key_points()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var inProgress = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var abandonedAfter = DateTime.UtcNow;

        var response = await client.PostAsync("/api/exploration/tour-executions/active/abandonment", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(execution => execution.Id == inProgress.Id);
        stored.Status.Should().Be(TourExecutionStatus.Abandoned);
        stored.AbandonedAt.Should().BeOnOrAfter(abandonedAfter);
        stored.ReachedKeyPoints.Select(reached => reached.KeyPointId).Should()
            .Equal(inProgress.ReachedKeyPoints.Select(reached => reached.KeyPointId));
    }

    [Fact]
    public async Task Tourist_without_a_tour_in_progress_cannot_abandon_a_tour_and_no_session_changes()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var completed = TourExecutionSeed.SecondExplorersMonasteriesCompleted;
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count(execution => execution.TouristId == WellKnownUsers.SecondExplorer);

        var response = await client.PostAsync("/api/exploration/tour-executions/active/abandonment", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count(execution => execution.TouristId == WellKnownUsers.SecondExplorer).Should().Be(executionCountBefore);
        var stored = assertContext.TourExecutions.Single(execution => execution.Id == completed.Id);
        stored.Status.Should().Be(TourExecutionStatus.Completed);
        stored.AbandonedAt.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_abandon_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/exploration/tour-executions/active/abandonment", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_abandon_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync("/api/exploration/tour-executions/active/abandonment", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_resumes_an_abandoned_tour_and_it_is_stored_in_progress_with_the_pause_and_the_same_reached_key_points()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var abandoned = TourExecutionSeed.SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint;

        var response = await client.PostAsync($"/api/exploration/tour-executions/{abandoned.Id}/resumption", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == abandoned.Id);
        stored.Status.Should().Be(TourExecutionStatus.InProgress);
        stored.Pauses.Should().ContainSingle();
        stored.ReachedKeyPointCount.Should().Be(abandoned.ReachedKeyPointCount);
    }

    [Fact]
    public async Task Tourist_with_another_tour_in_progress_cannot_resume_an_abandoned_one_and_it_stays_abandoned()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var abandoned = TourExecutionSeed.ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked;

        var response = await client.PostAsync($"/api/exploration/tour-executions/{abandoned.Id}/resumption", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Single(stored => stored.Id == abandoned.Id).Status.Should().Be(TourExecutionStatus.Abandoned);
    }

    [Fact]
    public async Task Tourist_cannot_resume_another_tourists_session_and_it_stays_abandoned()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var othersExecution = TourExecutionSeed.SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint;

        var response = await client.PostAsync($"/api/exploration/tour-executions/{othersExecution.Id}/resumption", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Single(stored => stored.Id == othersExecution.Id).Status.Should().Be(TourExecutionStatus.Abandoned);
    }

    [Fact]
    public async Task Anonymous_user_cannot_resume_a_tour()
    {
        var client = Factory.CreateClient();
        var abandoned = TourExecutionSeed.SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint;

        var response = await client.PostAsync($"/api/exploration/tour-executions/{abandoned.Id}/resumption", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_resume_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var abandoned = TourExecutionSeed.SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint;

        var response = await client.PostAsync($"/api/exploration/tour-executions/{abandoned.Id}/resumption", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_finds_a_detail_of_a_reached_key_point_and_it_is_stored_with_the_time_it_was_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        var keyPoint = TourSeed.PublishedSuboticaWithDetails.KeyPoints[1];
        var detail = keyPoint.Details[0];
        var foundAfter = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/found-details",
            new FindDetailDto(keyPoint.Id, detail.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        var found = stored.FoundDetails.Should().ContainSingle(found => found.DetailId == detail.Id).Which;
        found.KeyPointId.Should().Be(keyPoint.Id);
        found.FoundAt.Should().BeOnOrAfter(foundAfter);
    }

    [Fact]
    public async Task Tourist_finds_the_first_detail_in_a_session_stored_before_details_could_be_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        var keyPoint = TourSeed.PublishedSuboticaWithDetails.KeyPoints[1];
        var detail = keyPoint.Details[0];
        RemoveStoredFoundDetailsOfExecution(execution.Id);

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/found-details",
            new FindDetailDto(keyPoint.Id, detail.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.FoundDetails.Should().ContainSingle().Which.DetailId.Should().Be(detail.Id);
    }

    [Fact]
    public async Task Tourist_cannot_find_a_detail_in_another_tourists_session_and_nothing_is_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var othersExecution = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        var keyPoint = TourSeed.PublishedSuboticaWithDetails.KeyPoints[1];

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{othersExecution.Id}/found-details",
            new FindDetailDto(keyPoint.Id, keyPoint.Details[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == othersExecution.Id);
        stored.FoundDetails.Should().HaveCount(othersExecution.FoundDetails.Count);
    }

    [Fact]
    public async Task Tourist_cannot_find_a_detail_in_an_abandoned_session_and_nothing_is_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var abandoned = TourExecutionSeed.ExplorersSuboticaAbandonedAfterFirstKeyPoint;
        var keyPoint = TourSeed.PublishedSuboticaWithDetails.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{abandoned.Id}/found-details",
            new FindDetailDto(keyPoint.Id, keyPoint.Details[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == abandoned.Id);
        stored.FoundDetails.Should().HaveCount(abandoned.FoundDetails.Count);
    }

    [Fact]
    public async Task Anonymous_user_cannot_find_a_detail()
    {
        var client = Factory.CreateClient();
        var execution = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        var keyPoint = TourSeed.PublishedSuboticaWithDetails.KeyPoints[1];

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/found-details",
            new FindDetailDto(keyPoint.Id, keyPoint.Details[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_find_a_detail()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var execution = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        var keyPoint = TourSeed.PublishedSuboticaWithDetails.KeyPoints[1];

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/found-details",
            new FindDetailDto(keyPoint.Id, keyPoint.Details[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_unlocks_the_story_of_a_key_point_whose_challenge_is_no_longer_active_and_it_is_stored_as_unlocked_without_solving()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristAtRetiredQuiz, "explorer");
        var execution = TourExecutionSeed.OldTownInProgressWithRetiredQuizKeyPointReached;
        var keyPoint = TourSeed.PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.KeyPoints[0];
        var unlockedAfter = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/unlocked-key-points",
            new UnlockStoryDto(keyPoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        var unlocked = stored.UnlockedKeyPoints.Should().ContainSingle(unlocked => unlocked.KeyPointId == keyPoint.Id).Which;
        unlocked.UnlockedBy.Should().Be(StoryUnlockMethod.ChallengeInactive);
        unlocked.UnlockedAt.Should().BeOnOrAfter(unlockedAfter);
    }

    [Fact]
    public async Task Tourist_who_solved_the_active_challenge_before_the_tour_unlocks_the_story_and_it_is_stored_as_unlocked_by_solving()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristWhoSolvedLocationChallengeBeforeTour, "explorer");
        var execution = TourExecutionSeed.FutoskiParkInProgressWithChallengeSolvedBeforeTourKeyPointReached;
        var keyPoint = TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.KeyPoints[0];
        var unlockedAfter = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/unlocked-key-points",
            new UnlockStoryDto(keyPoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        var unlocked = stored.UnlockedKeyPoints.Should().ContainSingle(unlocked => unlocked.KeyPointId == keyPoint.Id).Which;
        unlocked.UnlockedBy.Should().Be(StoryUnlockMethod.Solving);
        unlocked.UnlockedAt.Should().BeOnOrAfter(unlockedAfter);
    }

    [Fact]
    public async Task Two_simultaneous_unlocks_of_the_same_story_store_it_only_once()
    {
        var first = Factory.CreateClientFor(TourExecutionSeed.TouristWhoSolvedLocationChallengeBeforeTour, "explorer");
        var second = Factory.CreateClientFor(TourExecutionSeed.TouristWhoSolvedLocationChallengeBeforeTour, "explorer");
        var execution = TourExecutionSeed.FutoskiParkInProgressWithChallengeSolvedBeforeTourKeyPointReached;
        var keyPoint = TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.KeyPoints[0];
        var path = $"/api/exploration/tour-executions/{execution.Id}/unlocked-key-points";

        var responses = await Task.WhenAll(first.PostAsJsonAsync(path, new UnlockStoryDto(keyPoint.Id)),
            second.PostAsJsonAsync(path, new UnlockStoryDto(keyPoint.Id)));

        responses.Should().ContainSingle(response => response.StatusCode == HttpStatusCode.NoContent);
        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent
            || response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.Conflict);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.UnlockedKeyPoints.Should().ContainSingle(unlocked => unlocked.KeyPointId == keyPoint.Id);
    }

    [Fact]
    public async Task Tourist_cannot_unlock_the_story_of_a_key_point_whose_challenge_is_not_solved_and_nothing_is_unlocked()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristAtUnsolvedLocationChallenge, "explorer");
        var execution = TourExecutionSeed.FutoskiParkInProgressWithUnsolvedChallengeKeyPointReached;
        var keyPoint = TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/unlocked-key-points",
            new UnlockStoryDto(keyPoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.UnlockedKeyPoints.Should().HaveCount(execution.UnlockedKeyPoints.Count);
    }

    [Fact]
    public async Task Tourist_who_reaches_a_key_point_with_an_active_unsolved_challenge_has_it_stored_as_not_solved_when_reached()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristApproachingUnsolvedLocationChallenge, "explorer");
        var execution = TourExecutionSeed.FutoskiParkInProgressWithNothingReached;
        var keyPoint = TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.KeyPoints[0];

        var response = await client.PostAsJsonAsync("/api/exploration/tour-executions/active/position-checks",
            new CheckPositionDto(keyPoint.Location.Latitude, keyPoint.Location.Longitude));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.ReachedKeyPoints.Should().ContainSingle(reached => reached.KeyPointId == keyPoint.Id)
            .Which.WasChallengeSolvedWhenReached.Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_unlock_a_story()
    {
        var client = Factory.CreateClient();
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var keyPoint = TourSeed.PublishedVineyardsByBicycleEasy.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/unlocked-key-points",
            new UnlockStoryDto(keyPoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_unlock_a_story()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var keyPoint = TourSeed.PublishedVineyardsByBicycleEasy.KeyPoints[0];

        var response = await client.PostAsJsonAsync($"/api/exploration/tour-executions/{execution.Id}/unlocked-key-points",
            new UnlockStoryDto(keyPoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // Only the monasteries, which have a time by car, are started in a new session here.
    private static StartTourDto StartOf(Guid tourId, double latitude, double longitude) =>
        new(tourId, latitude, longitude, TransportMode.Car, DateTimeOffset.UtcNow.ToOffset(LocalOffset), null, null);
}
