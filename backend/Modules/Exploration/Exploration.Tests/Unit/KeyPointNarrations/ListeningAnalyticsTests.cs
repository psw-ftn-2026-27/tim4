using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.KeyPointNarrations;

public class ListeningAnalyticsTests
{
    private const double TakeDuration = 100;

    private readonly ListeningAnalytics _analytics = new();
    private readonly NarrationListening _listening = new();

    [Fact]
    public void Analytics_cover_only_the_key_points_with_a_story_in_tour_order()
    {
        var tour = CreateDraftTour();
        var narrations = new List<KeyPointNarration> { Story(tour, 2), Story(tour, 0) };
        Publish(tour, narrations);

        var stats = _analytics.Analyze(tour, narrations, []);

        stats.KeyPoints.Select(keyPoint => keyPoint.KeyPointId).Should().Equal(tour.KeyPoints[0].Id, tour.KeyPoints[2].Id);
    }

    [Fact]
    public void Key_point_counts_the_sessions_that_reached_it_and_every_playback_with_replays()
    {
        var tour = CreateDraftTour();
        var story = Story(tour, 0);
        Publish(tour, [story]);
        var listenedTwice = Session(tour, 1);
        _listening.Record(listenedTwice, story, story.KeyPointId, 30, DateTime.UtcNow);
        _listening.Record(listenedTwice, story, story.KeyPointId, 40, DateTime.UtcNow);
        var notListened = Session(tour, 1);

        var stats = _analytics.Analyze(tour, [story], [listenedTwice, notListened]).KeyPoints.Single();

        stats.ReachedCount.Should().Be(2);
        stats.PlayCount.Should().Be(2);
        stats.ReplayCount.Should().Be(1);
    }

    [Fact]
    public void Completion_rate_and_average_share_are_out_of_the_sessions_that_played_the_story()
    {
        var tour = CreateDraftTour();
        var story = Story(tour, 0);
        Publish(tour, [story]);
        var heardToTheEnd = Listened(tour, story, 100);
        var stoppedHalfway = Listened(tour, story, 50);
        var notListened = Session(tour, 1);

        var stats = _analytics.Analyze(tour, [story], [heardToTheEnd, stoppedHalfway, notListened]).KeyPoints.Single();

        stats.CompletionRate.Should().Be(0.5);
        stats.AverageListenedShare.Should().Be(0.75);
    }

    [Fact]
    public void Average_stop_second_and_heatmap_count_only_the_listenings_stopped_before_the_end()
    {
        var tour = CreateDraftTour();
        var story = Story(tour, 0);
        Publish(tour, [story]);
        var sessions = new List<TourExecution>
        {
            Listened(tour, story, 12),
            Listened(tour, story, 18),
            Listened(tour, story, 60),
            Listened(tour, story, 95)
        };

        var stats = _analytics.Analyze(tour, [story], sessions).KeyPoints.Single();

        stats.AverageStopSecond.Should().Be(30);
        stats.StopHeatmap.Should().HaveCount(ListeningAnalytics.HeatmapParts);
        stats.StopHeatmap[2].Should().Be(1);
        stats.StopHeatmap[3].Should().Be(1);
        stats.StopHeatmap[12].Should().Be(1);
        stats.StopHeatmap.Sum().Should().Be(3);
    }

    [Fact]
    public void Story_nobody_played_has_no_rates_or_averages()
    {
        var tour = CreateDraftTour();
        var story = Story(tour, 0);
        Publish(tour, [story]);

        var stats = _analytics.Analyze(tour, [story], [Session(tour, 1)]).KeyPoints.Single();

        stats.CompletionRate.Should().BeNull();
        stats.AverageListenedShare.Should().BeNull();
        stats.AverageStopSecond.Should().BeNull();
        stats.StopHeatmap.Should().OnlyContain(count => count == 0);
    }

    [Fact]
    public void Authors_voice_is_compared_with_generated_audio_by_completion_rate()
    {
        var tour = CreateDraftTour();
        var recorded = Story(tour, 0);
        var uploaded = Story(tour, 1, NarrationSource.Uploaded);
        var generated = Story(tour, 2, NarrationSource.Generated);
        Publish(tour, [recorded, uploaded, generated]);
        var session = Session(tour, 3);
        _listening.Record(session, recorded, recorded.KeyPointId, 100, DateTime.UtcNow);
        _listening.Record(session, uploaded, uploaded.KeyPointId, 10, DateTime.UtcNow);
        _listening.Record(session, generated, generated.KeyPointId, 95, DateTime.UtcNow);

        var stats = _analytics.Analyze(tour, [recorded, uploaded, generated], [session]);

        stats.AuthorVoiceCompletionRate.Should().Be(0.5);
        stats.GeneratedCompletionRate.Should().Be(1);
    }

    [Fact]
    public void Weakest_key_point_is_the_one_with_the_lowest_completion_rate()
    {
        var tour = CreateDraftTour();
        var first = Story(tour, 0);
        var second = Story(tour, 1);
        Publish(tour, [first, second]);
        var session = Session(tour, 2);
        _listening.Record(session, first, first.KeyPointId, 100, DateTime.UtcNow);
        _listening.Record(session, second, second.KeyPointId, 10, DateTime.UtcNow);

        var stats = _analytics.Analyze(tour, [first, second], [session]);

        stats.WeakestKeyPointId.Should().Be(second.KeyPointId);
    }

    [Fact]
    public void Of_equally_weak_key_points_the_earliest_in_tour_order_is_the_weakest()
    {
        var tour = CreateDraftTour();
        var first = Story(tour, 0);
        var second = Story(tour, 1);
        Publish(tour, [first, second]);
        var session = Session(tour, 2);
        _listening.Record(session, first, first.KeyPointId, 10, DateTime.UtcNow);
        _listening.Record(session, second, second.KeyPointId, 10, DateTime.UtcNow);

        var stats = _analytics.Analyze(tour, [second, first], [session]);

        stats.WeakestKeyPointId.Should().Be(first.KeyPointId);
    }

    [Fact]
    public void Tour_whose_stories_nobody_played_has_no_weakest_key_point_and_no_comparison()
    {
        var tour = CreateDraftTour();
        var story = Story(tour, 0);
        Publish(tour, [story]);

        var stats = _analytics.Analyze(tour, [story], []);

        stats.WeakestKeyPointId.Should().BeNull();
        stats.AuthorVoiceCompletionRate.Should().BeNull();
        stats.GeneratedCompletionRate.Should().BeNull();
    }

    [Fact]
    public void Draft_tour_has_no_listening_analytics()
    {
        var tour = CreateDraftTour();

        var analyze = () => _analytics.Analyze(tour, [], []);

        analyze.Should().Throw<DomainException>();
    }

    private TourExecution Listened(Tour tour, KeyPointNarration story, double seconds)
    {
        var session = Session(tour, 1);
        _listening.Record(session, story, story.KeyPointId, seconds, DateTime.UtcNow);
        return session;
    }

    // A session in progress that has reached the given number of the tour's first key points.
    private static TourExecution Session(Tour tour, int reachedKeyPoints)
    {
        var session = new TourExecution(tour.Id, Guid.NewGuid(), new Location(45.25, 19.85), DateTime.UtcNow);
        foreach (var keyPoint in tour.KeyPoints.Take(reachedKeyPoints))
        {
            session.ReachKeyPoint(keyPoint.Id, null, false, DateTime.UtcNow);
        }
        return session;
    }

    // Stories change only while the tour is a draft, so they are added before the tour is published.
    private static KeyPointNarration Story(Tour tour, int keyPointIndex, NarrationSource source = NarrationSource.Recorded)
    {
        var editing = new NarrationEditing();
        var voice = source == NarrationSource.Generated ? new VoiceSettings("sr-RS-zenski", 1) : null;
        var narration = editing.AddTake(tour, tour.KeyPoints[keyPointIndex].Id, tour.AuthorId, null,
            new NarrationTakeContent(source, new AudioClip("prica.webm", TakeDuration), new Transcript("Ovde je nekada bila pijaca."), voice), DateTime.UtcNow);
        editing.ChooseActiveTake(tour, tour.AuthorId, narration, narration.Takes[0].Id);
        return narration;
    }

    private static void Publish(Tour tour, List<KeyPointNarration> narrations)
    {
        new TourPublishing().Publish(tour, narrations, new TourPricing(TourPricingType.Free, null), []);
    }

    private static Tour CreateDraftTour()
    {
        var tour = new Tour(Guid.NewGuid(), "Šetnja", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        tour.AddKeyPoint(new KeyPoint("Treća", "Treća tačka.", "/images/treca.jpg", null, new Location(45.27, 19.87), true), 2);
        return tour;
    }
}
