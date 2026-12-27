using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class ExecutionHistoryTests
{
    private static readonly Guid Tourist = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = Start.AddDays(20);

    // Neighbouring places are one hundredth of a degree of latitude apart, which is about 1.11 km.
    private static readonly Location South = new(45.25, 19.85);
    private static readonly Location Middle = new(45.26, 19.85);
    private static readonly Location North = new(45.27, 19.85);

    [Fact]
    public void Walked_distance_is_the_sum_of_the_distances_between_the_recorded_positions()
    {
        var execution = Begin(CreateTour("Šetnja", "grad"), Start);
        execution.RecordPosition(South, Start);
        execution.RecordPosition(Middle, Start.AddMinutes(10));
        execution.RecordPosition(South, Start.AddMinutes(20));

        var distance = execution.WalkedDistanceInKm();

        distance.Should().BeApproximately(2.22, 0.01);
    }

    [Fact]
    public void Pause_counts_neither_in_the_duration_nor_in_the_walked_distance()
    {
        var tour = CreateTour("Šetnja", "grad");
        var execution = Begin(tour, Start);
        execution.RecordPosition(South, Start.AddMinutes(10));
        execution.Abandon(Start.AddMinutes(20));
        new TourResuming().Resume(execution, [execution], true, Start.AddDays(3));
        execution.RecordPosition(Middle, Start.AddDays(3));
        execution.RecordPosition(North, Start.AddDays(3).AddMinutes(30));
        execution.Abandon(Start.AddDays(3).AddMinutes(40));

        var summary = new ExecutionHistory().Summarize([execution], [tour], Now);

        var past = summary.Executions.Should().ContainSingle().Which;
        past.DurationInMinutes.Should().Be(60);
        past.WalkedKm.Should().BeApproximately(1.11, 0.01);
        execution.WalkedPathParts().Should().HaveCount(2);
    }

    [Fact]
    public void Session_without_a_recorded_path_has_no_walked_distance()
    {
        var execution = Begin(CreateTour("Šetnja", "grad"), Start);

        execution.WalkedDistanceInKm().Should().Be(0);
        execution.WalkedPathParts().Should().BeEmpty();
    }

    [Fact]
    public void Session_in_progress_lasts_until_now_and_does_not_count_in_the_completion_percent()
    {
        var tour = CreateTour("Šetnja", "grad");
        var completed = Completed(tour, Start, 60);
        var inProgress = Begin(tour, Now.AddMinutes(-15));

        var summary = new ExecutionHistory().Summarize([completed, inProgress], [tour], Now);

        summary.Executions[0].DurationInMinutes.Should().Be(15);
        summary.CompletionPercent.Should().Be(100);
    }

    [Fact]
    public void Sessions_are_listed_from_the_latest_with_the_percent_of_reached_key_points()
    {
        var tour = CreateTour("Šetnja", "grad");
        var completed = Completed(tour, Start, 60);
        var abandoned = AbandonedAfterFirstKeyPoint(tour, Start.AddDays(1));

        var summary = new ExecutionHistory().Summarize([completed, abandoned], [tour], Now);

        summary.Executions.Select(past => past.ExecutionId).Should().Equal(abandoned.Id, completed.Id);
        summary.Executions.Select(past => past.ReachedPercent).Should().Equal(33, 100);
    }

    [Fact]
    public void Statistics_count_completed_and_abandoned_sessions_and_average_only_the_completed_ones()
    {
        var tour = CreateTour("Šetnja", "grad");
        var first = Completed(tour, Start, 60);
        var second = Completed(tour, Start.AddDays(1), 90);
        var abandoned = AbandonedAfterFirstKeyPoint(tour, Start.AddDays(2));

        var summary = new ExecutionHistory().Summarize([first, second, abandoned], [tour], Now);

        summary.CompletedCount.Should().Be(2);
        summary.AbandonedCount.Should().Be(1);
        summary.CompletionPercent.Should().Be(67);
        summary.AverageCompletedMinutes.Should().Be(75);
    }

    [Fact]
    public void Favorite_tags_are_the_three_found_on_the_most_completed_tours()
    {
        var museums = CreateTour("Muzeji", "muzej", "grad");
        var parks = CreateTour("Parkovi", "priroda", "grad");
        var abandonedTour = CreateTour("Vinarije", "vino");
        var fortress = CreateTour("Tvrđava", "istorija", "muzej");
        var executions = new List<TourExecution>
        {
            Completed(museums, Start, 60),
            Completed(parks, Start.AddDays(1), 60),
            Completed(parks, Start.AddDays(2), 60),
            Completed(fortress, Start.AddDays(3), 60),
            AbandonedAfterFirstKeyPoint(abandonedTour, Start.AddDays(4))
        };

        var summary = new ExecutionHistory().Summarize(executions, [museums, parks, abandonedTour, fortress], Now);

        summary.FavoriteTags.Should().Equal("grad", "muzej", "istorija");
    }

    [Fact]
    public void Tourist_without_sessions_has_an_empty_history()
    {
        var summary = new ExecutionHistory().Summarize([], [], Now);

        summary.Executions.Should().BeEmpty();
        summary.CompletionPercent.Should().Be(0);
        summary.WalkedKm.Should().Be(0);
        summary.AverageCompletedMinutes.Should().BeNull();
        summary.FavoriteTags.Should().BeEmpty();
    }

    private static TourExecution Begin(Tour tour, DateTime startedAt)
    {
        return new TourExecution(tour.Id, Tourist, South, startedAt);
    }

    private static TourExecution Completed(Tour tour, DateTime startedAt, int minutes)
    {
        var execution = Begin(tour, startedAt);
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, startedAt.AddMinutes(1));
        execution.ReachKeyPoint(tour.KeyPoints[1].Id, null, false, startedAt.AddMinutes(2));
        execution.ReachKeyPoint(tour.KeyPoints[2].Id, null, true, startedAt.AddMinutes(minutes));
        return execution;
    }

    private static TourExecution AbandonedAfterFirstKeyPoint(Tour tour, DateTime startedAt)
    {
        var execution = Begin(tour, startedAt);
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, startedAt.AddMinutes(10));
        execution.Abandon(startedAt.AddMinutes(20));
        return execution;
    }

    private static Tour CreateTour(string name, params string[] tags)
    {
        var tour = new Tour(Guid.NewGuid(), name, new string('a', 100), TourDifficulty.Easy, [.. tags], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, South, true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, Middle, true), 1);
        tour.AddKeyPoint(new KeyPoint("Treća", "Treća tačka.", "/images/treca.jpg", null, North, true), 2);
        tour.Publish(new TourPricing(TourPricingType.Free, null), []);
        return tour;
    }
}
