using System.Globalization;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourPlanTests
{
    // July 4, 2026 is a Saturday.
    private static readonly Departure SaturdayAtTen = On("2026-07-04T10:00", TransportMode.Walking);
    private static readonly Availability Closed = new([], [], true);

    [Theory]
    [InlineData("2026-07-04T09:00", null)]
    [InlineData("2026-07-04T16:15", null)]
    [InlineData("2026-07-04T16:16", UnavailabilityReason.ClosesBeforeStayEnds)]
    [InlineData("2026-07-04T08:59", UnavailabilityReason.OutsideOpeningHours)]
    [InlineData("2026-10-03T10:00", UnavailabilityReason.OutOfSeason)]
    // Sunday and Monday are open all day, so a stay may run over the midnight between them.
    [InlineData("2026-07-05T23:30", null)]
    [InlineData("2026-07-05T23:14:30", null)]
    public void Place_is_available_only_when_it_is_open_from_arrival_until_45_minutes_later(string arrival, UnavailabilityReason? expected)
    {
        var tour = CreateTour([], false);
        tour.ChangeAvailability(tour.KeyPoints[0].Id, new Availability(
            [new Season(5, 1, 9, 30)],
            [
                new OpeningHours(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(17, 0)),
                new OpeningHours(DayOfWeek.Sunday, new TimeOnly(0, 0), new TimeOnly(23, 59)),
                new OpeningHours(DayOfWeek.Monday, new TimeOnly(0, 0), new TimeOnly(23, 59))
            ],
            false));

        var plan = new PathPlanning().PlanFor(tour, On(arrival, TransportMode.Walking), []);

        plan.Stops[0].Reason.Should().Be(expected);
        plan.Stops[0].IsVisited.Should().Be(expected is null);
    }

    // A calculated arrival can miss the whole minute by a fraction of a second.
    [Theory]
    [InlineData(1, "11:00")]
    [InlineData(2, "11:30")]
    public void Later_key_point_reached_in_the_minute_it_opens_is_kept(int index, string opening)
    {
        var tour = CreateTour([], false);
        tour.ChangeAvailability(tour.KeyPoints[index].Id, new Availability(
            [], [new OpeningHours(DayOfWeek.Saturday, TimeOnly.Parse(opening, CultureInfo.InvariantCulture), new TimeOnly(17, 0))], false));

        var plan = new PathPlanning().PlanFor(tour, SaturdayAtTen, []);

        plan.Stops[index].Outcome.Should().Be(PlannedStopOutcome.Kept, "arrival {0:O}", plan.Stops[index].Arrival);
    }

    // The museum is open when the tourist would reach the closed key point at 11:00, but it is farther
    // away, so the tourist would reach it only at 12:00, too close to its closing.
    [Fact]
    public void Closed_key_point_is_replaced_by_the_first_alternative_open_when_the_tourist_reaches_it()
    {
        var tour = CreateTour([1], false);
        var closed = tour.KeyPoints[1];
        tour.AddAlternative(closed.Id, "Muzej", new Location(45.04, 19.8), "Priča o muzeju.");
        tour.AddAlternative(closed.Id, "Park", new Location(45.03, 19.8), "Priča o parku.");
        tour.AddAlternative(closed.Id, "Kej", new Location(45.02, 19.8), "Priča o keju.");
        tour.ChangeAlternativeAvailability(closed.Id, closed.Alternatives[0].Id,
            new Availability([], [new OpeningHours(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(12, 15))], false));

        var plan = new PathPlanning().PlanFor(tour, SaturdayAtTen, []);

        plan.Stops.Select(stop => stop.Outcome).Should().Equal(PlannedStopOutcome.Kept, PlannedStopOutcome.Replaced, PlannedStopOutcome.Kept);
        plan.Stops[1].Alternative!.Name.Should().Be("Park");
        plan.Stops[1].Reason.Should().Be(UnavailabilityReason.TemporarilyClosed);
        plan.Stops[1].KeyPointArrival.Should().BeCloseTo(At("2026-07-04T11:00"), TimeSpan.FromSeconds(1));
        plan.Stops[1].Arrival.Should().BeCloseTo(At("2026-07-04T11:30"), TimeSpan.FromSeconds(1));
    }

    [Theory]
    [InlineData(new int[0], false, new[] { "10:00", "11:00", "11:30" }, 90)]
    [InlineData(new[] { 1 }, true, new[] { "10:00", "11:30", "12:30" }, 150)]
    [InlineData(new[] { 1 }, false, new[] { "10:00", "11:00", "10:30" }, 30)]
    [InlineData(new[] { 0 }, false, new[] { "10:00", "10:00", "10:30" }, 30)]
    public void Time_is_shared_by_distance_and_later_arrivals_follow_the_changed_path_at_the_same_pace(
        int[] closed, bool hasAlternative, string[] arrivals, int minutes)
    {
        var tour = CreateTour(closed, hasAlternative);

        var plan = new PathPlanning().PlanFor(tour, SaturdayAtTen, []);

        plan.Stops.Select(stop => stop.Arrival.AddSeconds(30).ToString("HH:mm", CultureInfo.InvariantCulture)).Should().Equal(arrivals);
        plan.Duration.Should().BeCloseTo(TimeSpan.FromMinutes(minutes), TimeSpan.FromSeconds(1));
    }

    [Theory]
    [InlineData(new int[0], false, StoryRating.Complete, new string[0])]
    [InlineData(new[] { 1 }, true, StoryRating.Complete, new string[0])]
    [InlineData(new[] { 1 }, false, StoryRating.Shortened, new string[0])]
    [InlineData(new[] { 0 }, false, StoryRating.Incomplete, new[] { "Trg slobode" })]
    [InlineData(new[] { 1, 2 }, false, StoryRating.Incomplete, new string[0])]
    public void Story_is_rated_by_the_dropped_key_points_and_by_how_many_are_left(
        int[] closed, bool hasAlternative, StoryRating rating, string[] missing)
    {
        var tour = CreateTour(closed, hasAlternative);

        var plan = new PathPlanning().PlanFor(tour, SaturdayAtTen, []);

        plan.Rating.Should().Be(rating);
        plan.MissingEssentialKeyPoints.Select(keyPoint => keyPoint.Name).Should().Equal(missing);
    }

    [Theory]
    [InlineData(new[] { 0 }, true)]
    [InlineData(new[] { 1, 2 }, false)]
    public void Tour_can_be_toured_while_at_least_two_places_are_left(int[] closed, bool expected)
    {
        var tour = CreateTour(closed, false);

        var plan = new PathPlanning().PlanFor(tour, SaturdayAtTen, []);

        plan.CanBeToured.Should().Be(expected);
    }

    [Fact]
    public void Plan_cannot_be_made_for_a_transport_without_a_time()
    {
        var tour = CreateTour([], false);

        var planning = () => new PathPlanning().PlanFor(tour, On("2026-07-04T10:00", TransportMode.Car), []);

        planning.Should().Throw<DomainException>();
    }

    // The key points lie on one meridian, where 0.01 degrees take 30 minutes on foot: the second is 60
    // minutes from the first, and the third is on the way back, 30 minutes from both. Only the first is
    // essential. The alternative of the second is 90 minutes from the first and 60 from the third.
    // One such tour must not stop a search that rates every tour.
    [Fact]
    public void Tour_with_an_extreme_duration_and_a_distant_alternative_can_still_be_planned()
    {
        var tour = CreateTour([], false);
        tour.AddTransportTime(TransportMode.Car, int.MaxValue);
        tour.ChangeAvailability(tour.KeyPoints[1].Id, Closed);
        tour.AddAlternative(tour.KeyPoints[1].Id, "Daleko", new Location(-45, -160), "Priča.");

        var plan = new PathPlanning().PlanFor(tour, On("2026-07-04T10:00", TransportMode.Car), []);

        plan.Stops[1].Outcome.Should().Be(PlannedStopOutcome.Replaced);
    }

    private static Tour CreateTour(int[] closed, bool hasAlternative)
    {
        var tour = new Tour(Guid.NewGuid(), "Šetnja gradom", "Opis ture.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 90);
        tour.AddKeyPoint(new KeyPoint("Trg slobode", "Opis tačke.", "/images/trg.jpg", null, new Location(45, 19.8), true), 0);
        tour.AddKeyPoint(new KeyPoint("Tvrđava", "Opis tačke.", "/images/tvrdjava.jpg", null, new Location(45.02, 19.8), true), 2);
        tour.AddKeyPoint(new KeyPoint("Most", "Opis tačke.", "/images/most.jpg", null, new Location(45.01, 19.8), true), 3);
        tour.MarkAsSecondary(tour.KeyPoints[1].Id);
        tour.MarkAsSecondary(tour.KeyPoints[2].Id);
        foreach (var index in closed)
        {
            tour.ChangeAvailability(tour.KeyPoints[index].Id, Closed);
        }
        if (hasAlternative)
        {
            tour.AddAlternative(tour.KeyPoints[1].Id, "Park", new Location(45.03, 19.8), "Priča o parku.");
        }
        return tour;
    }

    private static Departure On(string moment, TransportMode transport) =>
        new(At(moment), transport, At(moment));

    private static DateTime At(string moment) =>
        DateTime.Parse(moment, CultureInfo.InvariantCulture);
}
