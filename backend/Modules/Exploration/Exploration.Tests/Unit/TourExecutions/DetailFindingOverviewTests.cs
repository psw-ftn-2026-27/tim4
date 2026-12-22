using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class DetailFindingOverviewTests
{
    private static readonly Guid TouristId = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Latest_session_that_was_not_abandoned_is_counted_for_a_tour()
    {
        var tour = CreateTour("Šetnja");
        var older = Begin(tour, Start);
        older.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, Start.AddMinutes(10));
        older.ReachKeyPoint(tour.KeyPoints[1].Id, null, true, Start.AddMinutes(20));
        var latest = Begin(tour, Start.AddDays(1));
        latest.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, Start.AddDays(1).AddMinutes(10));
        latest.FindDetail(tour.KeyPoints[0].Id, tour.KeyPoints[0].Details[0].Id, Start.AddDays(1).AddMinutes(12));
        latest.ReachKeyPoint(tour.KeyPoints[1].Id, null, true, Start.AddDays(1).AddMinutes(20));
        var abandoned = Begin(tour, Start.AddDays(2));
        abandoned.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, Start.AddDays(2).AddMinutes(10));
        abandoned.FindDetail(tour.KeyPoints[0].Id, tour.KeyPoints[0].Details[0].Id, Start.AddDays(2).AddMinutes(11));
        abandoned.FindDetail(tour.KeyPoints[0].Id, tour.KeyPoints[0].Details[1].Id, Start.AddDays(2).AddMinutes(12));
        abandoned.Abandon(Start.AddDays(2).AddMinutes(15));

        var summary = new DetailFindingOverview().Summarize([older, latest, abandoned], [tour]);

        summary.Tours.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { ExecutionId = latest.Id, FoundCount = 1, DetailCount = 3 });
        summary.FoundCount.Should().Be(1);
    }

    [Fact]
    public void Only_the_details_of_reached_key_points_are_counted()
    {
        var tour = CreateTour("Šetnja");
        var execution = Begin(tour, Start);
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, Start.AddMinutes(10));

        var summary = new DetailFindingOverview().Summarize([execution], [tour]);

        summary.DetailCount.Should().Be(tour.KeyPoints[0].Details.Count);
        summary.Tours.Should().ContainSingle().Which.DetailCount.Should().Be(tour.KeyPoints[0].Details.Count);
    }

    [Fact]
    public void Tour_without_details_on_its_reached_key_points_is_left_out()
    {
        var tourWithDetails = CreateTour("Sa detaljima");
        var tourWithoutReachedDetails = new Tour(Guid.NewGuid(), "Bez detalja", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tourWithoutReachedDetails.AddTransportTime(TransportMode.Walking, 60);
        tourWithoutReachedDetails.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        tourWithoutReachedDetails.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        tourWithoutReachedDetails.AddKeyPointDetail(tourWithoutReachedDetails.KeyPoints[1].Id, "Zvono", "Zvono je izliveno u Pešti.", new DetailFrame(40, 40, 20, 20));
        tourWithoutReachedDetails.Publish(new TourPricing(TourPricingType.Free, null), []);
        var withDetails = Begin(tourWithDetails, Start);
        withDetails.ReachKeyPoint(tourWithDetails.KeyPoints[0].Id, null, false, Start.AddMinutes(10));
        var withoutReachedDetails = Begin(tourWithoutReachedDetails, Start.AddDays(1));
        withoutReachedDetails.ReachKeyPoint(tourWithoutReachedDetails.KeyPoints[0].Id, null, false, Start.AddDays(1).AddMinutes(10));

        var summary = new DetailFindingOverview().Summarize([withDetails, withoutReachedDetails], [tourWithDetails, tourWithoutReachedDetails]);

        summary.Tours.Select(tour => tour.TourId).Should().Equal(tourWithDetails.Id);
        summary.VisitedTourCount.Should().Be(1);
    }

    [Fact]
    public void Percents_average_time_to_find_and_last_find_are_computed_from_the_finds()
    {
        var tour = CreateTour("Šetnja");
        var execution = Begin(tour, Start);
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, Start.AddMinutes(10));
        execution.FindDetail(tour.KeyPoints[0].Id, tour.KeyPoints[0].Details[0].Id, Start.AddMinutes(14));
        execution.ReachKeyPoint(tour.KeyPoints[1].Id, null, true, Start.AddMinutes(30));
        execution.FindDetail(tour.KeyPoints[1].Id, tour.KeyPoints[1].Details[0].Id, Start.AddMinutes(40));

        var summary = new DetailFindingOverview().Summarize([execution], [tour]);

        summary.FoundPercent.Should().Be(67);
        summary.Tours.Should().ContainSingle().Which.FoundPercent.Should().Be(67);
        summary.AverageMinutesToFind.Should().Be(7);
        summary.LastFind.Should().Be(new LastFind(tour.KeyPoints[1].Details[0].Name, tour.Name, Start.AddMinutes(40)));
    }

    [Fact]
    public void Tour_with_most_missed_details_is_chosen_among_completed_ones_and_the_later_completed_wins_a_tie()
    {
        var earlierCompleted = CreateTour("Ranije završena");
        var laterCompleted = CreateTour("Kasnije završena");
        var inProgress = CreateTour("U toku");
        var earlier = Begin(earlierCompleted, Start);
        earlier.ReachKeyPoint(earlierCompleted.KeyPoints[0].Id, null, false, Start.AddMinutes(10));
        earlier.FindDetail(earlierCompleted.KeyPoints[0].Id, earlierCompleted.KeyPoints[0].Details[0].Id, Start.AddMinutes(12));
        earlier.ReachKeyPoint(earlierCompleted.KeyPoints[1].Id, null, true, Start.AddMinutes(20));
        var later = Begin(laterCompleted, Start.AddDays(1));
        later.ReachKeyPoint(laterCompleted.KeyPoints[0].Id, null, false, Start.AddDays(1).AddMinutes(10));
        later.FindDetail(laterCompleted.KeyPoints[0].Id, laterCompleted.KeyPoints[0].Details[0].Id, Start.AddDays(1).AddMinutes(12));
        later.ReachKeyPoint(laterCompleted.KeyPoints[1].Id, null, true, Start.AddDays(1).AddMinutes(20));
        var unfinished = Begin(inProgress, Start.AddDays(2));
        unfinished.ReachKeyPoint(inProgress.KeyPoints[0].Id, null, false, Start.AddDays(2).AddMinutes(10));
        unfinished.ReachKeyPoint(inProgress.KeyPoints[1].Id, null, false, Start.AddDays(2).AddMinutes(20));

        var summary = new DetailFindingOverview().Summarize([earlier, later, unfinished], [earlierCompleted, laterCompleted, inProgress]);

        summary.MostMissedTour.Should().Be(new MostMissedTour(laterCompleted.Id, laterCompleted.Name, later.Id, 2));
    }

    private static TourExecution Begin(Tour tour, DateTime startedAt) =>
        new(tour.Id, TouristId, new Location(45.24, 19.84), startedAt);

    // Two key points: the first with two details, the second with one.
    private static Tour CreateTour(string name)
    {
        var tour = new Tour(Guid.NewGuid(), name, new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        tour.AddKeyPointDetail(tour.KeyPoints[0].Id, "Kapija", "Kapija je stara dva veka.", new DetailFrame(10, 10, 20, 20));
        tour.AddKeyPointDetail(tour.KeyPoints[0].Id, "Grb", "Grb je postavljen posle rata.", new DetailFrame(50, 10, 20, 20));
        tour.AddKeyPointDetail(tour.KeyPoints[1].Id, "Zvono", "Zvono je izliveno u Pešti.", new DetailFrame(40, 40, 20, 20));
        tour.Publish(new TourPricing(TourPricingType.Free, null), []);
        return tour;
    }
}
