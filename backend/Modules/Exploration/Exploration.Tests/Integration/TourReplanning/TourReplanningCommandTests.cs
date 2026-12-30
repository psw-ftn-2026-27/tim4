using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReplanning;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourReplanning;

public class TourReplanningCommandTests : BaseIntegrationTest
{
    private const string ReportUrl = "/api/exploration/tour-executions/active/closed-places";
    private const string AcceptUrl = "/api/exploration/tour-executions/active/accepted-plan-changes";
    private const string DeclineUrl = "/api/exploration/tour-executions/active/declined-plan-changes";

    // The seeded report is made at the current moment in UTC, so the tourists are in UTC too.
    private static readonly DateTimeOffset Moment = DateTimeOffset.UtcNow;
    private static readonly Tour Karlovci = TourSeed.PublishedKarlovciWithAlternative;

    public TourReplanningCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Report_changes_only_the_reporters_session_and_the_first_one_of_the_day_notifies_the_author()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristAtFirstKeyPointOfPlan, "explorer");
        var execution = TourExecutionSeed.KarlovciPlannedWithNothingReached;
        var othersExecution = TourExecutionSeed.KarlovciOfAnotherTouristWithNothingReached;
        var placeId = Karlovci.KeyPoints[0].Id;
        var offset = TimeSpan.FromHours(9);
        var notificationCountBefore = await CountAuthorsNotificationsAsync();

        var response = await client.PostAsJsonAsync(ReportUrl, new ReportClosedDto(placeId, Moment.ToOffset(offset)));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ReplanningResultDto>(JsonOptions);
        result!.Status.Should().Be(TourExecutionStatus.InProgress);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        var closed = stored.ClosedPlaces.Should().ContainSingle().Which;
        closed.PlaceId.Should().Be(placeId);
        closed.IsReportedByTourist.Should().BeTrue();
        closed.RecordedAt.Offset.Should().Be(offset);
        stored.Plan!.Stops[0].Outcome.Should().Be(PlannedStopOutcome.Dropped);
        var others = assertContext.TourExecutions.Single(stored => stored.Id == othersExecution.Id);
        others.Plan!.Stops.Should().OnlyContain(stop => stop.Outcome == PlannedStopOutcome.Kept);
        others.ClosedPlaces.Should().BeEmpty();
        (await CountAuthorsNotificationsAsync()).Should().Be(notificationCountBefore + 1);
    }

    [Fact]
    public async Task Second_report_of_a_place_on_the_same_day_is_stored_without_another_notification()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristBeforeReportedKeyPoint, "explorer");
        var execution = TourExecutionSeed.KarlovciWithFirstKeyPointReached;
        var notificationCountBefore = await CountAuthorsNotificationsAsync();

        var response = await client.PostAsJsonAsync(ReportUrl, new ReportClosedDto(Karlovci.KeyPoints[1].Id, Moment));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.ClosedPlaces.Should().ContainSingle();
        stored.RemainingStops()[0].PlaceId.Should().Be(Karlovci.KeyPoints[1].Alternatives[0].Id);
        (await CountAuthorsNotificationsAsync()).Should().Be(notificationCountBefore);
    }

    [Fact]
    public async Task Place_that_is_not_next_in_the_plan_cannot_be_reported_and_nothing_changes()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristAtFirstKeyPointOfPlan, "explorer");
        var notificationCountBefore = await CountAuthorsNotificationsAsync();

        var response = await client.PostAsJsonAsync(ReportUrl, new ReportClosedDto(Karlovci.KeyPoints[2].Id, Moment));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        AssertUnchanged(TourExecutionSeed.KarlovciPlannedWithNothingReached);
        (await CountAuthorsNotificationsAsync()).Should().Be(notificationCountBefore);
    }

    [Fact]
    public async Task Accepted_change_replaces_the_reported_place_and_is_not_a_new_report()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristPlanningKarlovci, "explorer");
        var execution = TourExecutionSeed.KarlovciOfAnotherTouristWithNothingReached;
        var keyPoint = Karlovci.KeyPoints[1];

        var response = await client.PostAsJsonAsync(AcceptUrl, new PlanChangeDto([keyPoint.Id], Moment));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ReplanningResultDto>(JsonOptions);
        result!.Status.Should().Be(TourExecutionStatus.InProgress);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.Plan!.Stops[1].AlternativeId.Should().Be(keyPoint.Alternatives[0].Id);
        var closed = stored.ClosedPlaces.Should().ContainSingle().Which;
        closed.PlaceId.Should().Be(keyPoint.Id);
        closed.IsReportedByTourist.Should().BeFalse();
    }

    [Fact]
    public async Task Declined_change_leaves_the_plan_and_is_remembered()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristPlanningKarlovci, "explorer");
        var execution = TourExecutionSeed.KarlovciOfAnotherTouristWithNothingReached;
        var placeId = Karlovci.KeyPoints[1].Id;

        var response = await client.PostAsJsonAsync(DeclineUrl, new PlanChangeDto([placeId], Moment));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(stored => stored.Id == execution.Id);
        stored.Plan!.Stops.Should().OnlyContain(stop => stop.Outcome == PlannedStopOutcome.Kept);
        stored.ClosedPlaces.Should().BeEmpty();
        var declined = stored.DeclinedChanges.Should().ContainSingle().Which;
        declined.PlaceId.Should().Be(placeId);
        declined.Cause.Should().Be(PlanChangeCause.TouristReport);
    }

    // The explorer's session was started before plans existed.
    [Theory]
    [InlineData(AcceptUrl)]
    [InlineData(DeclineUrl)]
    public async Task Change_cannot_be_answered_in_a_session_without_a_plan(string url)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;

        var response = await client.PostAsJsonAsync(url, new PlanChangeDto([TourSeed.PublishedVineyardsByBicycleEasy.KeyPoints[1].Id], Moment));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        AssertUnchanged(execution);
    }

    [Fact]
    public async Task Tourist_without_a_tour_in_progress_cannot_report_a_place()
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristWithoutLastKeyPoint, "explorer");

        var response = await client.PostAsJsonAsync(ReportUrl, new ReportClosedDto(Karlovci.KeyPoints[0].Id, Moment));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        AssertUnchanged(TourExecutionSeed.KarlovciCompletedWithoutLastKeyPoint);
    }

    [Theory]
    [InlineData(AcceptUrl)]
    [InlineData(DeclineUrl)]
    public async Task Tourist_without_a_tour_in_progress_cannot_answer_a_change(string url)
    {
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristWithoutLastKeyPoint, "explorer");

        var response = await client.PostAsJsonAsync(url, new PlanChangeDto([Karlovci.KeyPoints[1].Id], Moment));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        AssertUnchanged(TourExecutionSeed.KarlovciCompletedWithoutLastKeyPoint);
    }

    [Fact]
    public async Task Anonymous_user_cannot_report_a_place()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(ReportUrl, new ReportClosedDto(Karlovci.KeyPoints[0].Id, Moment));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_report_a_place()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(ReportUrl, new ReportClosedDto(Karlovci.KeyPoints[0].Id, Moment));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(AcceptUrl)]
    [InlineData(DeclineUrl)]
    public async Task Anonymous_user_cannot_answer_a_change(string url)
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(url, new PlanChangeDto([Karlovci.KeyPoints[1].Id], Moment));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(AcceptUrl)]
    [InlineData(DeclineUrl)]
    public async Task Administrator_cannot_answer_a_change(string url)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(url, new PlanChangeDto([Karlovci.KeyPoints[1].Id], Moment));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private void AssertUnchanged(TourExecution execution)
    {
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Single(stored => stored.Id == execution.Id).Version.Should().Be(execution.Version);
    }

    // The context of Notifications is not open to this project, so the author's notifications are read
    // through that module's own endpoint. They stay between tests, so a count is compared with an earlier one.
    private async Task<int> CountAuthorsNotificationsAsync()
    {
        var client = Factory.CreateClientFor(Karlovci.AuthorId, "explorer");
        var page = await client.GetFromJsonAsync<NotificationPage>("/api/notifications?pageSize=100", JsonOptions);
        return page!.Items.Count(notification => notification.Link == $"/exploration/mine/{Karlovci.Id}/availability");
    }

    private sealed record NotificationPage(List<ReceivedNotification> Items);

    private sealed record ReceivedNotification(string? Link);
}
