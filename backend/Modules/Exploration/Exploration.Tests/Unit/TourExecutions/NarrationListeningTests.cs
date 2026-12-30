using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class NarrationListeningTests
{
    private const double TakeDuration = 100;

    private readonly NarrationListening _listening = new();
    private static readonly Guid Author = Guid.NewGuid();

    // Stories change only while their tour is a draft; whether the tour is published does not
    // matter for listening, so the tour stays a draft here.
    private readonly Tour _tour = CreateDraftTour();

    private Guid _firstKeyPointId => _tour.KeyPoints[0].Id;
    private Guid _lastKeyPointId => _tour.KeyPoints[1].Id;

    [Fact]
    public void First_playback_of_a_reached_key_points_story_records_the_seconds_heard_and_the_active_take()
    {
        var execution = SessionWithFirstKeyPointReached();
        var narration = StoryWithActiveTake(_firstKeyPointId);

        _listening.Record(execution, narration, _firstKeyPointId, 40, DateTime.UtcNow);

        var listened = execution.GetListening(_firstKeyPointId)!;
        listened.TakeId.Should().Be(narration.ActiveTakeId!.Value);
        listened.ListenedSeconds.Should().Be(40);
        listened.ReplayCount.Should().Be(0);
    }

    [Fact]
    public void Later_playback_counts_as_a_replay_and_keeps_the_furthest_second_reached()
    {
        var execution = SessionWithFirstKeyPointReached();
        var narration = StoryWithActiveTake(_firstKeyPointId);
        _listening.Record(execution, narration, _firstKeyPointId, 60, DateTime.UtcNow);

        _listening.Record(execution, narration, _firstKeyPointId, 20, DateTime.UtcNow);

        var listened = execution.GetListening(_firstKeyPointId)!;
        listened.ListenedSeconds.Should().Be(60);
        listened.ReplayCount.Should().Be(1);
    }

    [Theory]
    [InlineData(89, false)]
    [InlineData(90, true)]
    [InlineData(100, true)]
    public void Listening_is_complete_once_a_playback_reaches_ninety_percent_of_the_take(double seconds, bool isCompleted)
    {
        var execution = SessionWithFirstKeyPointReached();

        _listening.Record(execution, StoryWithActiveTake(_firstKeyPointId), _firstKeyPointId, seconds, DateTime.UtcNow);

        execution.GetListening(_firstKeyPointId)!.IsCompleted.Should().Be(isCompleted);
    }

    [Theory]
    [InlineData(100.5)]
    [InlineData(-1)]
    public void Seconds_heard_cannot_be_negative_or_longer_than_the_take(double seconds)
    {
        var execution = SessionWithFirstKeyPointReached();

        var record = () => _listening.Record(execution, StoryWithActiveTake(_firstKeyPointId), _firstKeyPointId, seconds, DateTime.UtcNow);

        record.Should().Throw<DomainException>();
        execution.ListenedNarrations.Should().BeEmpty();
    }

    [Theory]
    [InlineData(35, false)]
    [InlineData(36, true)]
    public void Listening_to_a_trimmed_take_is_complete_at_ninety_percent_of_its_trimmed_part(double seconds, bool isCompleted)
    {
        var execution = SessionWithFirstKeyPointReached();

        _listening.Record(execution, StoryWithActiveTrimmedTake(_firstKeyPointId), _firstKeyPointId, seconds, DateTime.UtcNow);

        execution.GetListening(_firstKeyPointId)!.IsCompleted.Should().Be(isCompleted);
    }

    [Fact]
    public void Seconds_heard_cannot_be_longer_than_the_trimmed_part_of_the_take()
    {
        var execution = SessionWithFirstKeyPointReached();

        var record = () => _listening.Record(execution, StoryWithActiveTrimmedTake(_firstKeyPointId), _firstKeyPointId, 41, DateTime.UtcNow);

        record.Should().Throw<DomainException>();
        execution.ListenedNarrations.Should().BeEmpty();
    }

    [Fact]
    public void Story_of_a_key_point_that_is_not_reached_cannot_be_listened_to()
    {
        var execution = SessionWithFirstKeyPointReached();

        var record = () => _listening.Record(execution, StoryWithActiveTake(_lastKeyPointId), _lastKeyPointId, 10, DateTime.UtcNow);

        record.Should().Throw<DomainException>();
        execution.ListenedNarrations.Should().BeEmpty();
    }

    [Fact]
    public void Key_point_without_a_story_cannot_be_listened_to()
    {
        var execution = SessionWithFirstKeyPointReached();

        var record = () => _listening.Record(execution, null, _firstKeyPointId, 10, DateTime.UtcNow);

        record.Should().Throw<DomainException>();
    }

    [Fact]
    public void Story_of_another_tour_cannot_be_listened_to_in_this_session()
    {
        var execution = SessionWithFirstKeyPointReached();
        var otherTour = CreateDraftTour();
        var othersStory = StoryWithActiveTake(otherTour, otherTour.KeyPoints[0].Id);

        var record = () => _listening.Record(execution, othersStory, othersStory.KeyPointId, 10, DateTime.UtcNow);

        record.Should().Throw<DomainException>();
    }

    [Fact]
    public void Abandoned_session_records_no_listening()
    {
        var execution = SessionWithFirstKeyPointReached();
        execution.Abandon(DateTime.UtcNow);

        var record = () => _listening.Record(execution, StoryWithActiveTake(_firstKeyPointId), _firstKeyPointId, 10, DateTime.UtcNow);

        record.Should().Throw<DomainException>();
        execution.ListenedNarrations.Should().BeEmpty();
    }

    [Fact]
    public void Completed_session_records_listening_to_the_story_of_the_key_point_that_completed_it()
    {
        var execution = CompletedSession();

        _listening.Record(execution, StoryWithActiveTake(_lastKeyPointId), _lastKeyPointId, 30, DateTime.UtcNow);

        execution.GetListening(_lastKeyPointId)!.ListenedSeconds.Should().Be(30);
    }

    [Fact]
    public void Completed_session_records_no_listening_to_the_stories_of_earlier_key_points()
    {
        var execution = CompletedSession();

        var record = () => _listening.Record(execution, StoryWithActiveTake(_firstKeyPointId), _firstKeyPointId, 30, DateTime.UtcNow);

        record.Should().Throw<DomainException>();
        execution.ListenedNarrations.Should().BeEmpty();
    }

    [Fact]
    public void Key_point_without_a_story_has_no_story_even_before_it_is_reached()
    {
        var execution = SessionWithFirstKeyPointReached();

        var status = _listening.StatusOf(execution, null, _lastKeyPointId);

        status.Should().Be(NarrationStatus.NoStory);
    }

    [Fact]
    public void Key_point_the_plan_replaces_has_no_story_to_hear_at_its_alternative()
    {
        var now = new DateTimeOffset(2026, 7, 4, 10, 0, 0, TimeSpan.Zero);
        var plan = new ExecutionPlan(TransportMode.Walking, now.DateTime,
        [
            new ExecutionStop(_firstKeyPointId, Guid.NewGuid(), PlannedStopOutcome.Replaced, UnavailabilityReason.OutOfSeason, now.DateTime),
            new ExecutionStop(_lastKeyPointId, null, PlannedStopOutcome.Kept, null, now.DateTime.AddHours(1))
        ]);
        var execution = new TourExecution(_tour.Id, Guid.NewGuid(), new Location(45.25, 19.85), plan, [], now);
        execution.ReachKeyPoint(_firstKeyPointId, null, false, now.UtcDateTime);

        var status = _listening.StatusOf(execution, StoryWithActiveTake(_firstKeyPointId), _firstKeyPointId);

        status.Should().Be(NarrationStatus.NoStory);
    }

    [Fact]
    public void Story_of_a_key_point_that_is_not_reached_is_unreached()
    {
        var execution = SessionWithFirstKeyPointReached();

        var status = _listening.StatusOf(execution, StoryWithActiveTake(_lastKeyPointId), _lastKeyPointId);

        status.Should().Be(NarrationStatus.Unreached);
    }

    [Fact]
    public void Story_heard_less_than_ninety_percent_is_not_listened()
    {
        var execution = SessionWithFirstKeyPointReached();
        var narration = StoryWithActiveTake(_firstKeyPointId);
        _listening.Record(execution, narration, _firstKeyPointId, 50, DateTime.UtcNow);

        var status = _listening.StatusOf(execution, narration, _firstKeyPointId);

        status.Should().Be(NarrationStatus.NotListened);
    }

    [Fact]
    public void Story_heard_to_the_end_is_listened()
    {
        var execution = SessionWithFirstKeyPointReached();
        var narration = StoryWithActiveTake(_firstKeyPointId);
        _listening.Record(execution, narration, _firstKeyPointId, TakeDuration, DateTime.UtcNow);

        var status = _listening.StatusOf(execution, narration, _firstKeyPointId);

        status.Should().Be(NarrationStatus.Listened);
    }

    private TourExecution SessionWithFirstKeyPointReached()
    {
        var execution = new TourExecution(_tour.Id, Guid.NewGuid(), new Location(45.25, 19.85), DateTime.UtcNow);
        execution.ReachKeyPoint(_firstKeyPointId, null, false, DateTime.UtcNow);
        return execution;
    }

    private TourExecution CompletedSession()
    {
        var execution = SessionWithFirstKeyPointReached();
        execution.ReachKeyPoint(_lastKeyPointId, null, true, DateTime.UtcNow);
        return execution;
    }

    private KeyPointNarration StoryWithActiveTake(Guid keyPointId) => StoryWithActiveTake(_tour, keyPointId);

    private static KeyPointNarration StoryWithActiveTake(Tour tour, Guid keyPointId)
    {
        var editing = new NarrationEditing();
        var narration = editing.AddTake(tour, keyPointId, Author, null,
            new NarrationTakeContent(NarrationSource.Recorded, new AudioClip("prica.webm", TakeDuration), new Transcript("Ovde je nekada bila pijaca."), null), DateTime.UtcNow);
        editing.ChooseActiveTake(tour, Author, narration, narration.Takes[0].Id);
        return narration;
    }

    // The take is 100 s long; tourists hear its 40 s from the 10th to the 50th second.
    private KeyPointNarration StoryWithActiveTrimmedTake(Guid keyPointId)
    {
        var narration = StoryWithActiveTake(keyPointId);
        new NarrationEditing().TrimTake(_tour, Author, narration, narration.Takes[0].Id, new AudioTrim(10, 50));
        return narration;
    }

    private static Tour CreateDraftTour()
    {
        var tour = new Tour(Author, "Šetnja", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        return tour;
    }
}
