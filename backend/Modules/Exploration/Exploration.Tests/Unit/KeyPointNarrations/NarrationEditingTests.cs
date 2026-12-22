using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.KeyPointNarrations;

public class NarrationEditingTests
{
    private static readonly Guid Author = Guid.NewGuid();
    private static readonly AudioClip Audio = new("/audio/prica.webm", 60);
    private static readonly Transcript Text = new("Pre sto godina ovde je bila pijaca.");

    [Fact]
    public void First_take_of_a_key_point_starts_its_story()
    {
        var tour = CreateDraftTour();
        var keyPoint = tour.KeyPoints[0];

        var narration = AddRecordedTake(tour, keyPoint.Id, null);

        narration.KeyPointId.Should().Be(keyPoint.Id);
        narration.Takes.Should().ContainSingle();
    }

    [Fact]
    public void Story_cannot_change_once_the_tour_is_published()
    {
        var tour = CreateDraftTour();
        var narration = AddRecordedTake(tour, tour.KeyPoints[0].Id, null);
        tour.Publish(new TourPricing(TourPricingType.Free, null), []);

        var add = () => AddRecordedTake(tour, tour.KeyPoints[0].Id, narration);

        add.Should().Throw<DomainException>();
    }

    [Fact]
    public void Author_cannot_add_a_story_to_another_authors_tour()
    {
        var tour = CreateDraftTour();

        var add = () => new NarrationEditing().AddTake(tour, tour.KeyPoints[0].Id, Guid.NewGuid(), null,
            new NarrationTakeContent(NarrationSource.Recorded, Audio, Text, null), DateTime.UtcNow);

        add.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Story_cannot_be_added_to_a_key_point_of_another_tour()
    {
        var tour = CreateDraftTour();

        var add = () => AddRecordedTake(tour, Guid.NewGuid(), null);

        add.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Story_of_one_key_point_cannot_take_a_take_meant_for_another()
    {
        var tour = CreateDraftTour();
        var narration = AddRecordedTake(tour, tour.KeyPoints[0].Id, null);

        var add = () => AddRecordedTake(tour, tour.KeyPoints[1].Id, narration);

        add.Should().Throw<DomainException>();
    }

    [Fact]
    public void Key_point_can_have_at_most_five_takes()
    {
        var tour = CreateDraftTour();
        var narration = CreateNarrationWithTakes(tour, KeyPointNarration.MaximumTakes);

        var add = () => AddRecordedTake(tour, tour.KeyPoints[0].Id, narration);

        add.Should().Throw<DomainException>();
    }

    [Fact]
    public void Full_story_is_refused_before_the_audio_of_a_new_take_is_made()
    {
        var tour = CreateDraftTour();
        var narration = CreateNarrationWithTakes(tour, KeyPointNarration.MaximumTakes);

        var check = () => new NarrationEditing().EnsureCanAddTake(tour, tour.KeyPoints[0].Id, Author, narration);

        check.Should().Throw<DomainException>();
    }

    [Fact]
    public void Story_of_a_published_tour_is_refused_before_the_audio_of_a_new_take_is_made()
    {
        var tour = CreateDraftTour();
        tour.Publish(new TourPricing(TourPricingType.Free, null), []);

        var check = () => new NarrationEditing().EnsureCanAddTake(tour, tour.KeyPoints[0].Id, Author, null);

        check.Should().Throw<DomainException>();
    }

    [Fact]
    public void Chosen_take_is_the_one_tourists_hear()
    {
        var tour = CreateDraftTour();
        var narration = CreateNarrationWithTakes(tour, 2);
        var second = narration.Takes[1];

        new NarrationEditing().ChooseActiveTake(tour, Author, narration, second.Id);

        narration.ActiveTake.Should().Be(second);
    }

    [Fact]
    public void Removing_the_take_tourists_hear_leaves_the_story_without_a_chosen_take()
    {
        var tour = CreateDraftTour();
        var narration = CreateNarrationWithTakes(tour, 2);
        var first = narration.Takes[0];
        new NarrationEditing().ChooseActiveTake(tour, Author, narration, first.Id);

        new NarrationEditing().RemoveTake(tour, Author, narration, first.Id);

        narration.IsReady.Should().BeFalse();
    }

    [Fact]
    public void Generated_take_requires_voice_settings()
    {
        var tour = CreateDraftTour();

        var add = () => new NarrationEditing().AddTake(tour, tour.KeyPoints[0].Id, Author, null,
            new NarrationTakeContent(NarrationSource.Generated, Audio, Text, null), DateTime.UtcNow);

        add.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(NarrationSource.Recorded)]
    [InlineData(NarrationSource.Uploaded)]
    public void Take_the_author_recorded_or_uploaded_has_no_voice_settings(NarrationSource source)
    {
        var tour = CreateDraftTour();

        var add = () => new NarrationEditing().AddTake(tour, tour.KeyPoints[0].Id, Author, null,
            new NarrationTakeContent(source, Audio, Text, new VoiceSettings("sr-zenski", 1)), DateTime.UtcNow);

        add.Should().Throw<DomainException>();
    }

    [Fact]
    public void Trimmed_take_plays_only_its_trimmed_part()
    {
        var tour = CreateDraftTour();
        var narration = AddRecordedTake(tour, tour.KeyPoints[0].Id, null);
        var take = narration.Takes[0];

        new NarrationEditing().TrimTake(tour, Author, narration, take.Id, new AudioTrim(5, 45));

        take.PlayedDurationInSeconds.Should().Be(40);
    }

    [Fact]
    public void Trim_cannot_end_after_the_recording()
    {
        var tour = CreateDraftTour();
        var narration = AddRecordedTake(tour, tour.KeyPoints[0].Id, null);
        var take = narration.Takes[0];

        var trim = () => new NarrationEditing().TrimTake(tour, Author, narration, take.Id,
            new AudioTrim(5, Audio.DurationInSeconds + 1));

        trim.Should().Throw<DomainException>();
        take.Trim.Should().BeNull();
    }

    [Fact]
    public void Take_without_its_trim_plays_the_whole_recording_again()
    {
        var tour = CreateDraftTour();
        var narration = AddRecordedTake(tour, tour.KeyPoints[0].Id, null);
        var take = narration.Takes[0];
        new NarrationEditing().TrimTake(tour, Author, narration, take.Id, new AudioTrim(5, 45));

        new NarrationEditing().RemoveTakeTrim(tour, Author, narration, take.Id);

        take.PlayedDurationInSeconds.Should().Be(Audio.DurationInSeconds);
    }

    [Fact]
    public void Take_cannot_be_trimmed_once_the_tour_is_published()
    {
        var tour = CreateDraftTour();
        var narration = AddRecordedTake(tour, tour.KeyPoints[0].Id, null);
        var take = narration.Takes[0];
        tour.Publish(new TourPricing(TourPricingType.Free, null), []);

        var trim = () => new NarrationEditing().TrimTake(tour, Author, narration, take.Id, new AudioTrim(5, 45));

        trim.Should().Throw<DomainException>();
    }

    private static KeyPointNarration CreateNarrationWithTakes(Tour tour, int count)
    {
        var narration = AddRecordedTake(tour, tour.KeyPoints[0].Id, null);
        for (var i = 1; i < count; i++)
        {
            AddRecordedTake(tour, tour.KeyPoints[0].Id, narration);
        }
        return narration;
    }

    private static KeyPointNarration AddRecordedTake(Tour tour, Guid keyPointId, KeyPointNarration? narration) =>
        new NarrationEditing().AddTake(tour, keyPointId, Author, narration,
            new NarrationTakeContent(NarrationSource.Recorded, Audio, Text, null), DateTime.UtcNow);

    private static Tour CreateDraftTour()
    {
        var tour = new Tour(Author, "Šetnja", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        return tour;
    }
}
