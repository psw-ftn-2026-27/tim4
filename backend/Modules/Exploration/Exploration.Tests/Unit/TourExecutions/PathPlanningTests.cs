using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

// The key points lie on one meridian, 30 minutes on foot from one to the next. The second one has an
// alternative at the place of the third.
public class PathPlanningTests
{
    // Shortly after midnight for the tourist, while it is still the day before in UTC.
    private static readonly DateTimeOffset Start = new(2026, 7, 4, 0, 30, 0, TimeSpan.FromHours(2));
    private static readonly PathPlanning Planning = new();

    [Fact]
    public void New_plan_keeps_the_reached_key_points_and_returns_no_reported_place()
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, Start.UtcDateTime);
        var alternativeId = tour.KeyPoints[1].Alternatives[0].Id;
        Report(tour, execution, tour.KeyPoints[1].Id, Start.AddMinutes(10));
        var firstPlan = execution.Plan!;

        Report(tour, execution, alternativeId, Start.AddMinutes(20));

        firstPlan.Stops.Select(stop => stop.PlaceId).Should()
            .Equal(tour.KeyPoints[0].Id, alternativeId, tour.KeyPoints[2].Id, tour.KeyPoints[3].Id);
        execution.Plan!.Stops.Select(stop => stop.Outcome).Should()
            .Equal(PlannedStopOutcome.Kept, PlannedStopOutcome.Dropped, PlannedStopOutcome.Kept, PlannedStopOutcome.Kept);
        execution.Plan.Stops[1].Reason.Should().Be(UnavailabilityReason.ReportedClosed);
        execution.HasReached(tour.KeyPoints[0].Id).Should().BeTrue();
        Planning.RateStory(tour, execution.Plan).Should().Be(StoryRating.Incomplete);
    }

    // The tourist stands at the second key point when they learn it is closed, so the third is 30 minutes away.
    [Fact]
    public void Rest_of_the_plan_starts_at_the_last_recorded_position_at_that_moment()
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, Start.UtcDateTime);
        execution.RecordPosition(tour.KeyPoints[1].Location, Start.UtcDateTime.AddHours(2));
        tour.CloseTemporarily(tour.KeyPoints[1].Alternatives[0].Id);

        Report(tour, execution, tour.KeyPoints[1].Id, Start.AddHours(2));

        execution.RemainingStops()[0].Arrival.Should().BeCloseTo(Start.DateTime.AddMinutes(150), TimeSpan.FromSeconds(1));
        execution.RemainingDuration().Should().BeCloseTo(TimeSpan.FromMinutes(60), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Only_the_next_place_of_the_plan_can_be_reported_so_a_repeated_report_drops_nothing_more()
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);
        Report(tour, execution, tour.KeyPoints[0].Id, Start);
        var planBefore = execution.Plan;

        var reportAgain = () => Report(tour, execution, tour.KeyPoints[0].Id, Start);

        reportAgain.Should().Throw<DomainException>();
        execution.Plan.Should().BeSameAs(planBefore);
        execution.ClosedPlaces.Should().ContainSingle();
    }

    [Fact]
    public void Key_points_are_reached_in_the_order_of_the_plan_and_a_replaced_one_at_its_alternative()
    {
        var tour = CreateTour();
        tour.CloseTemporarily(tour.KeyPoints[1].Id);
        tour.CloseTemporarily(tour.KeyPoints[2].Id);
        var execution = StartWithPlan(tour);
        var path = new[] { tour.KeyPoints[0].Location, tour.KeyPoints[1].Location, tour.KeyPoints[1].Alternatives[0].Location, tour.KeyPoints[3].Location };

        var outcomes = path.Select(position => new TourWalking().CheckPosition(tour, execution, position, false, Start.UtcDateTime)).ToList();

        outcomes.Should().Equal(PositionCheckOutcome.ReachedKeyPoint, PositionCheckOutcome.NotNear,
            PositionCheckOutcome.ReachedKeyPoint, PositionCheckOutcome.CompletedTour);
        execution.ReachedKeyPoints.Select(reached => reached.KeyPointId).Should()
            .Equal(tour.KeyPoints[0].Id, tour.KeyPoints[1].Id, tour.KeyPoints[3].Id);
        execution.Status.Should().Be(TourExecutionStatus.Completed);
    }

    [Theory]
    [InlineData(1, TourExecutionStatus.Completed)]
    [InlineData(0, TourExecutionStatus.Abandoned)]
    public void Session_without_places_left_is_completed_only_when_a_key_point_was_reached(int reachedCount, TourExecutionStatus expected)
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);
        foreach (var keyPoint in tour.KeyPoints.Take(reachedCount))
        {
            execution.ReachKeyPoint(keyPoint.Id, null, false, Start.UtcDateTime);
        }
        foreach (var keyPoint in tour.KeyPoints.Skip(reachedCount + 1))
        {
            tour.CloseTemporarily(keyPoint.Id);
        }
        tour.CloseTemporarily(tour.KeyPoints[1].Alternatives[0].Id);

        Report(tour, execution, tour.KeyPoints[reachedCount].Id, Start);

        execution.Status.Should().Be(expected);
    }

    // The place is open when the plan is made; the report, when there is one, is of another tourist.
    [Theory]
    [InlineData(true, null, null, new[] { PlanChangeCause.AuthorChange })]
    [InlineData(false, 0, null, new[] { PlanChangeCause.TouristReport })]
    [InlineData(false, -60, null, new PlanChangeCause[0])]
    [InlineData(true, null, PlanChangeCause.AuthorChange, new PlanChangeCause[0])]
    [InlineData(false, 0, PlanChangeCause.TouristReport, new PlanChangeCause[0])]
    [InlineData(true, 0, PlanChangeCause.TouristReport, new[] { PlanChangeCause.AuthorChange })]
    public void Tourist_is_warned_about_a_change_by_the_author_and_a_report_of_that_day_until_they_decline_it(
        bool isClosedByAuthor, int? reportedMinutesFromStart, PlanChangeCause? declined, PlanChangeCause[] expected)
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);
        var place = tour.KeyPoints[2];
        if (isClosedByAuthor)
        {
            tour.CloseTemporarily(place.Id);
        }
        if (declined is not null)
        {
            execution.KeepPlan([new PlanWarning(place.Id, place.Id, declined.Value, UnavailabilityReason.TemporarilyClosed, null)], Start);
        }
        List<PlaceReport> reports = reportedMinutesFromStart is null
            ? []
            : [new PlaceReport(tour.Id, place.Id, Guid.NewGuid(), Start.AddMinutes(reportedMinutesFromStart.Value))];

        var warnings = Planning.FindWarnings(tour, execution, reports, Start.AddMinutes(1));

        warnings.Select(warning => (warning.PlaceId, warning.Cause)).Should().Equal(expected.Select(cause => (place.Id, cause)));
    }

    [Fact]
    public void Place_whose_change_by_the_author_was_declined_stays_through_every_later_change_of_the_plan()
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);
        DeclineAuthorsClosing(tour, execution, tour.KeyPoints[3].Id, tour.KeyPoints[3].Id);

        Report(tour, execution, tour.KeyPoints[0].Id, Start.AddMinutes(1));
        var firstChange = execution.Plan!;
        Report(tour, execution, tour.KeyPoints[1].Id, Start.AddMinutes(2));

        firstChange.Stops[3].Outcome.Should().Be(PlannedStopOutcome.Kept);
        execution.Plan!.Stops[3].Outcome.Should().Be(PlannedStopOutcome.Kept);
        Planning.FindWarnings(tour, execution, [], Start.AddMinutes(3)).Should().BeEmpty();
    }

    // The key point itself is open again, but the tourist chose to go on to its alternative.
    [Fact]
    public void Alternative_whose_change_by_the_author_was_declined_stays_in_the_changed_plan()
    {
        var tour = CreateTour();
        tour.CloseTemporarily(tour.KeyPoints[1].Id);
        var execution = StartWithPlan(tour);
        var alternativeId = tour.KeyPoints[1].Alternatives[0].Id;
        DeclineAuthorsClosing(tour, execution, tour.KeyPoints[1].Id, alternativeId);
        tour.ChangeAvailability(tour.KeyPoints[1].Id, new Availability([], [], false));

        Report(tour, execution, tour.KeyPoints[0].Id, Start.AddMinutes(1));

        execution.Plan!.Stops[1].PlaceId.Should().Be(alternativeId);
        execution.Plan.Stops[1].Outcome.Should().Be(PlannedStopOutcome.Replaced);
    }

    [Fact]
    public void Place_whose_change_by_the_author_was_declined_leaves_the_plan_when_the_tourist_reports_it()
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);
        var placeId = tour.KeyPoints[0].Id;
        DeclineAuthorsClosing(tour, execution, placeId, placeId);

        Report(tour, execution, placeId, Start.AddMinutes(1));

        execution.Plan!.Stops[0].Outcome.Should().Be(PlannedStopOutcome.Dropped);
        execution.Plan.Stops[0].Reason.Should().Be(UnavailabilityReason.ReportedClosed);
    }

    [Fact]
    public void Place_that_does_not_belong_to_the_tour_cannot_be_left_out_of_its_plan()
    {
        var tour = CreateTour();
        var departure = new Departure(Start.DateTime, TransportMode.Walking, Start.DateTime);

        var plan = () => Planning.PlanFor(tour, departure, [Guid.NewGuid()]);

        plan.Should().Throw<DomainException>();
    }

    [Fact]
    public void Key_point_that_is_not_next_in_the_plan_cannot_be_reached()
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);

        var reach = () => execution.ReachKeyPoint(tour.KeyPoints[1].Id, null, false, Start.UtcDateTime);

        reach.Should().Throw<DomainException>();
        execution.ReachedKeyPoints.Should().BeEmpty();
    }

    [Fact]
    public void Tourist_is_not_warned_about_their_own_report()
    {
        var tour = CreateTour();
        var execution = StartWithPlan(tour);
        var report = new PlaceReport(tour.Id, tour.KeyPoints[2].Id, execution.TouristId, Start);

        var warnings = Planning.FindWarnings(tour, execution, [report], Start);

        warnings.Should().BeEmpty();
    }

    [Fact]
    public void Session_without_a_plan_walks_in_tour_order_and_its_places_cannot_be_reported()
    {
        var tour = CreateTour();
        var execution = new TourExecution(tour.Id, Guid.NewGuid(), tour.KeyPoints[0].Location, Start.UtcDateTime);
        tour.CloseTemporarily(tour.KeyPoints[1].Id);

        var outcomes = tour.KeyPoints
            .Take(3)
            .Select(keyPoint => new TourWalking().CheckPosition(tour, execution, keyPoint.Location, false, Start.UtcDateTime))
            .ToList();
        var report = () => Report(tour, execution, tour.KeyPoints[3].Id, Start);

        outcomes.Should().OnlyContain(outcome => outcome == PositionCheckOutcome.ReachedKeyPoint);
        execution.NextKeyPointId(tour.KeyPoints.Select(keyPoint => keyPoint.Id).ToList()).Should().Be(tour.KeyPoints[3].Id);
        report.Should().Throw<DomainException>();
        execution.Status.Should().Be(TourExecutionStatus.InProgress);
    }

    private static void Report(Tour tour, TourExecution execution, Guid placeId, DateTimeOffset now) =>
        execution.ReportClosed(placeId, Planning.PlanRest(tour, execution, [placeId], now), now);

    private static void DeclineAuthorsClosing(Tour tour, TourExecution execution, Guid keyPointId, Guid placeId)
    {
        tour.CloseTemporarily(placeId);
        execution.KeepPlan([new PlanWarning(keyPointId, placeId, PlanChangeCause.AuthorChange, UnavailabilityReason.TemporarilyClosed, null)], Start);
    }

    private static TourExecution StartWithPlan(Tour tour)
    {
        var plan = Planning.PlanFor(tour, new Departure(Start.DateTime, TransportMode.Walking, Start.DateTime), []);
        return new TourExecution(tour.Id, Guid.NewGuid(), tour.KeyPoints[0].Location, ExecutionPlan.Of(plan), [], Start);
    }

    private static Tour CreateTour()
    {
        var tour = new Tour(Guid.NewGuid(), "Šetnja", "Opis ture.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 90);
        tour.AddKeyPoint(new KeyPoint("Prva", "Opis tačke.", "/images/prva.jpg", null, new Location(45, 19.8), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Opis tačke.", "/images/druga.jpg", null, new Location(45.01, 19.8), true), 1);
        tour.AddKeyPoint(new KeyPoint("Treća", "Opis tačke.", "/images/treca.jpg", null, new Location(45.02, 19.8), true), 2);
        tour.AddKeyPoint(new KeyPoint("Četvrta", "Opis tačke.", "/images/cetvrta.jpg", null, new Location(45.03, 19.8), true), 3);
        tour.AddAlternative(tour.KeyPoints[1].Id, "Park", new Location(45.02, 19.8), "Priča o parku.");
        return tour;
    }
}
