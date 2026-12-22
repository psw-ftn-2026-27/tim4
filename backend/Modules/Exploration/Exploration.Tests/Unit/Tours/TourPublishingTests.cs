using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourPublishingTests
{
    private static readonly Guid Author = Guid.NewGuid();
    private static readonly TourPricing Free = new(TourPricingType.Free, null);

    [Fact]
    public void Tour_cannot_be_published_while_a_story_has_takes_but_none_chosen()
    {
        var tour = CreateDraftTour();
        var narration = AddTake(tour, tour.KeyPoints[0].Id);

        var publish = () => new TourPublishing().Publish(tour, [narration], Free, []);

        publish.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_whose_stories_all_have_a_chosen_take_can_be_published()
    {
        var tour = CreateDraftTour();
        var narration = AddTake(tour, tour.KeyPoints[0].Id);
        new NarrationEditing().ChooseActiveTake(tour, Author, narration, narration.Takes[0].Id);

        new TourPublishing().Publish(tour, [narration], Free, []);

        tour.Status.Should().Be(TourStatus.Published);
    }

    [Fact]
    public void Story_of_a_removed_key_point_does_not_stop_publishing()
    {
        var tour = CreateDraftTour();
        var removed = new KeyPoint("Treća", "Treća tačka.", "/images/treca.jpg", null, new Location(45.27, 19.87), true);
        tour.AddKeyPoint(removed, 2);
        var narration = AddTake(tour, removed.Id);
        tour.RemoveKeyPoint(removed.Id, 1);

        new TourPublishing().Publish(tour, [narration], Free, []);

        tour.Status.Should().Be(TourStatus.Published);
    }

    private static KeyPointNarration AddTake(Tour tour, Guid keyPointId) =>
        new NarrationEditing().AddTake(tour, keyPointId, Author, null, new NarrationTakeContent(NarrationSource.Recorded, new AudioClip("/audio/prica.webm", 60), new Transcript("Pre sto godina ovde je bila pijaca."), null),
            DateTime.UtcNow);

    private static Tour CreateDraftTour()
    {
        var tour = new Tour(Author, "Šetnja", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        return tour;
    }
}
