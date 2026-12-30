using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecutions;

public class TourExecutionsQueryTests : BaseIntegrationTest
{
    public TourExecutionsQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Active_tour_holds_the_tour_name_its_key_points_the_progress_and_the_first_unreached_key_point_as_the_next_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;
        var tour = TourSeed.PublishedVineyardsByBicycleEasy;

        var active = await client.GetFromJsonAsync<ActiveTourDto>("/api/exploration/tour-executions/active", JsonOptions);

        active!.ExecutionId.Should().Be(execution.Id);
        active.TourName.Should().Be(tour.Name);
        active.KeyPoints.Select(keyPoint => keyPoint.Id).Should().Equal(tour.KeyPoints.Select(keyPoint => keyPoint.Id));
        active.NextKeyPointId.Should().Be(tour.KeyPoints[1].Id);
        active.ReachedKeyPointCount.Should().Be(execution.ReachedKeyPointCount);
    }

    [Fact]
    public async Task Tourist_is_warned_about_a_place_another_tourist_reported_today()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristPlanningKarlovci, "explorer");
        var tour = TourSeed.PublishedKarlovciWithAlternative;
        var moment = Uri.EscapeDataString(DateTimeOffset.UtcNow.ToString("O"));

        var active = await client.GetFromJsonAsync<ActiveTourDto>($"/api/exploration/tour-executions/active?moment={moment}", JsonOptions);

        var warning = active!.Warnings.Should().ContainSingle().Which;
        warning.PlaceId.Should().Be(tour.KeyPoints[1].Id);
        warning.PlaceName.Should().Be(tour.KeyPoints[1].Name);
        warning.Cause.Should().Be(PlanChangeCause.TouristReport);
        active.Plan!.Rating.Should().Be(StoryRating.Complete);
        active.Plan.RemainingMinutes.Should().Be(tour.TransportTimes[0].Minutes);
    }

    [Fact]
    public async Task Session_stored_before_plans_existed_goes_on_in_tour_order_without_a_plan_or_warnings()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedVineyardsByBicycleEasy;
        var moment = Uri.EscapeDataString(DateTimeOffset.UtcNow.ToString("O"));
        RemoveStoredPlanOfExecution(TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached.Id);

        var active = await client.GetFromJsonAsync<ActiveTourDto>($"/api/exploration/tour-executions/active?moment={moment}", JsonOptions);

        active!.NextKeyPointId.Should().Be(tour.KeyPoints[1].Id);
        active.Plan.Should().BeNull();
        active.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Active_tour_shows_the_alternative_and_its_story_in_place_of_the_key_point_it_replaces()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristWhoReachedAlternative, "explorer");
        var keyPoint = TourSeed.PublishedKarlovciWithAlternative.KeyPoints[1];
        var alternative = keyPoint.Alternatives[0];

        var active = await client.GetFromJsonAsync<ActiveTourDto>("/api/exploration/tour-executions/active", JsonOptions);

        active!.KeyPoints.Should().ContainSingle(shown => shown.PlaceId == alternative.Id).Which.Should().BeEquivalentTo(
            new ActiveKeyPointDto(keyPoint.Id, alternative.Id, alternative.Name, alternative.Location.Latitude,
                alternative.Location.Longitude, StoryState.NoChallenge, null));
        active.ReachedKeyPoints.Should().ContainEquivalentOf(new ReachedKeyPointDto(keyPoint.Id, alternative.Name, alternative.Story, null, []));
        active.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Session_holds_the_key_points_its_plan_left_out()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristWithoutLastKeyPoint, "explorer");
        var execution = TourExecutionSeed.KarlovciCompletedWithoutLastKeyPoint;
        var leftOut = TourSeed.PublishedKarlovciWithAlternative.KeyPoints[2];

        var shown = await client.GetFromJsonAsync<TourExecutionDto>($"/api/exploration/tour-executions/{execution.Id}", JsonOptions);

        shown!.Status.Should().Be(TourExecutionStatus.Completed);
        shown.LeftOutKeyPoints.Should().Equal(new LeftOutKeyPointDto(leftOut.Id, leftOut.Name, UnavailabilityReason.TemporarilyClosed));
    }

    [Fact]
    public async Task Active_tour_reveals_the_secrets_of_the_reached_key_points_only()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedVineyardsByBicycleEasy;
        var reachedKeyPoint = tour.KeyPoints[0];
        var unreachedKeyPoints = tour.KeyPoints.Skip(1).ToList();

        var active = await client.GetFromJsonAsync<ActiveTourDto>("/api/exploration/tour-executions/active", JsonOptions);

        active!.ReachedKeyPoints.Should().ContainEquivalentOf(new ReachedKeyPointDto(reachedKeyPoint.Id, reachedKeyPoint.Name, reachedKeyPoint.Secret, reachedKeyPoint.ImageAddress, []));
        active.ReachedKeyPoints.Select(keyPoint => keyPoint.Id).Should().NotIntersectWith(unreachedKeyPoints.Select(keyPoint => keyPoint.Id));
        active.ReachedKeyPoints.Select(keyPoint => keyPoint.Secret).Should().NotIntersectWith(unreachedKeyPoints.Select(keyPoint => keyPoint.Secret));
    }

    [Fact]
    public async Task Tourist_reads_their_completed_session_with_the_reached_key_points_and_their_secrets()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var completed = TourExecutionSeed.SecondExplorersMonasteriesCompleted;
        var tour = TourSeed.PublishedMonasteries;
        var expectedReached = completed.ReachedKeyPoints
            .Select(reached => tour.GetKeyPoint(reached.KeyPointId))
            .Select(keyPoint => new ReachedKeyPointDto(keyPoint.Id, keyPoint.Name, keyPoint.Secret, keyPoint.ImageAddress, []))
            .ToList();

        var response = await client.GetAsync($"/api/exploration/tour-executions/{completed.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var execution = await response.Content.ReadFromJsonAsync<TourExecutionDto>(JsonOptions);
        execution!.ExecutionId.Should().Be(completed.Id);
        execution.TourName.Should().Be(tour.Name);
        execution.Status.Should().Be(TourExecutionStatus.Completed);
        execution.ReachedKeyPoints.Should().BeEquivalentTo(expectedReached);
    }

    [Fact]
    public async Task Tourists_session_holds_its_walked_path_and_every_key_point_with_the_time_it_was_reached_or_none()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var abandoned = TourExecutionSeed.SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint;
        var tour = TourSeed.ArchivedOldTownWalk;

        var execution = await client.GetFromJsonAsync<TourExecutionDto>($"/api/exploration/tour-executions/{abandoned.Id}", JsonOptions);

        execution!.WalkedPath.Should().ContainSingle().Which.Should().Equal(
            abandoned.WalkedPositions.Select(walked => new LocationDto(walked.Location.Latitude, walked.Location.Longitude)));
        execution.WalkedKm.Should().BeApproximately(abandoned.WalkedDistanceInKm(), 0.001);
        execution.PlannedKeyPoints.Select(keyPoint => keyPoint.Id).Should().Equal(tour.KeyPoints.Select(keyPoint => keyPoint.Id));
        execution.PlannedKeyPoints[0].ReachedAt.Should().NotBeNull();
        execution.PlannedKeyPoints[1].ReachedAt.Should().BeNull();
    }

    [Fact]
    public async Task History_holds_only_the_tourists_own_sessions_and_offers_to_resume_only_the_one_that_can_be_resumed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var ownExecutionIds = TourExecutionSeed.All
            .Where(execution => execution.TouristId == WellKnownUsers.SecondExplorer)
            .Select(execution => execution.Id);

        var history = await client.GetFromJsonAsync<ExecutionHistoryDto>("/api/exploration/tour-executions", JsonOptions);

        history!.Executions.Select(past => past.ExecutionId).Should().BeEquivalentTo(ownExecutionIds);
        history.Executions.Where(past => past.CanResume).Should().ContainSingle()
            .Which.ExecutionId.Should().Be(TourExecutionSeed.SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint.Id);
    }

    [Fact]
    public async Task Anonymous_user_cannot_read_a_history()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/exploration/tour-executions");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Tourist_cannot_read_another_tourists_session()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var othersExecution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;

        var response = await client.GetAsync($"/api/exploration/tour-executions/{othersExecution.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tourist_without_a_tour_in_progress_gets_no_active_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync("/api/exploration/tour-executions/active");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Session_reveals_the_story_of_a_found_detail_only()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var completed = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        var expected = TourSeed.PublishedSuboticaWithDetails.KeyPoints
            .SelectMany(keyPoint => keyPoint.Details)
            .Select(detail => new
            {
                detail.Id,
                IsFound = completed.HasFound(detail.Id),
                Story = completed.HasFound(detail.Id) ? detail.Story : null
            })
            .ToList();

        var execution = await client.GetFromJsonAsync<TourExecutionDto>($"/api/exploration/tour-executions/{completed.Id}", JsonOptions);

        execution!.ReachedKeyPoints
            .SelectMany(keyPoint => keyPoint.Details)
            .Select(detail => new { detail.Id, detail.IsFound, detail.Story })
            .Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Session_hides_the_story_of_a_locked_key_point_and_shows_the_story_of_an_unlocked_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var abandoned = TourExecutionSeed.ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked;
        var unlockedKeyPoint = TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.KeyPoints[0];
        var lockedKeyPoint = TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.KeyPoints[1];

        var execution = await client.GetFromJsonAsync<TourExecutionDto>($"/api/exploration/tour-executions/{abandoned.Id}", JsonOptions);

        execution!.ReachedKeyPoints.Should().ContainSingle(keyPoint => keyPoint.Id == unlockedKeyPoint.Id)
            .Which.Secret.Should().Be(unlockedKeyPoint.Secret);
        execution.ReachedKeyPoints.Should().ContainSingle(keyPoint => keyPoint.Id == lockedKeyPoint.Id)
            .Which.Secret.Should().BeNull();
    }

    [Fact]
    public async Task Tourist_reads_the_overview_of_the_details_found_in_their_sessions()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var counted = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        var tour = TourSeed.PublishedSuboticaWithDetails;
        var detailCount = tour.KeyPoints.Where(keyPoint => counted.HasReached(keyPoint.Id)).Sum(keyPoint => keyPoint.Details.Count);
        var lastFound = counted.FoundDetails[^1];
        var lastFoundName = tour.GetKeyPoint(lastFound.KeyPointId).Details.Single(detail => detail.Id == lastFound.DetailId).Name;

        var response = await client.GetAsync("/api/exploration/tour-executions/my-details");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var overview = await response.Content.ReadFromJsonAsync<MyDetailsDto>(JsonOptions);
        overview!.Tours.Should().ContainEquivalentOf(new
        {
            TourId = tour.Id,
            TourName = tour.Name,
            ExecutionId = counted.Id,
            FoundCount = counted.FoundDetails.Count,
            DetailCount = detailCount
        });
        overview.LastFind!.DetailName.Should().Be(lastFoundName);
        overview.LastFind.TourName.Should().Be(tour.Name);
    }

    [Fact]
    public async Task Tourist_without_found_details_gets_an_empty_overview_without_the_sessions_of_others()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var othersExecution = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;

        var response = await client.GetAsync("/api/exploration/tour-executions/my-details");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var overview = await response.Content.ReadFromJsonAsync<MyDetailsDto>(JsonOptions);
        overview!.Tours.Select(tour => tour.ExecutionId).Should().NotContain(othersExecution.Id);
        overview.FoundCount.Should().Be(0);
        overview.AverageMinutesToFind.Should().BeNull();
        overview.LastFind.Should().BeNull();
    }

    [Fact]
    public async Task Session_stored_before_details_could_be_found_shows_every_detail_as_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var completed = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        RemoveStoredFoundDetailsOfExecution(completed.Id);

        var execution = await client.GetFromJsonAsync<TourExecutionDto>($"/api/exploration/tour-executions/{completed.Id}", JsonOptions);

        var details = execution!.ReachedKeyPoints.SelectMany(keyPoint => keyPoint.Details).ToList();
        details.Should().NotBeEmpty();
        details.Should().OnlyContain(detail => !detail.IsFound && detail.Story == null);
    }

    [Fact]
    public async Task Session_of_a_tour_whose_key_points_were_stored_before_details_existed_shows_no_details()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var completed = TourExecutionSeed.SecondExplorersMonasteriesCompleted;
        RemoveStoredDetailsOfKeyPoints(TourSeed.PublishedMonasteries.Id);

        var execution = await client.GetFromJsonAsync<TourExecutionDto>($"/api/exploration/tour-executions/{completed.Id}", JsonOptions);

        execution!.ReachedKeyPoints.Should().NotBeEmpty();
        execution.ReachedKeyPoints.Should().OnlyContain(keyPoint => keyPoint.Details.Count == 0);
    }

    [Fact]
    public async Task Overview_counts_no_finds_in_a_session_stored_before_details_could_be_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var counted = TourExecutionSeed.ExplorersSuboticaCompletedWithFirstDetailFound;
        RemoveStoredFoundDetailsOfExecution(counted.Id);

        var response = await client.GetAsync("/api/exploration/tour-executions/my-details");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var overview = await response.Content.ReadFromJsonAsync<MyDetailsDto>(JsonOptions);
        overview!.Tours.Single(tour => tour.ExecutionId == counted.Id).FoundCount.Should().Be(0);
        overview.FoundCount.Should().Be(0);
        overview.LastFind.Should().BeNull();
    }
}
