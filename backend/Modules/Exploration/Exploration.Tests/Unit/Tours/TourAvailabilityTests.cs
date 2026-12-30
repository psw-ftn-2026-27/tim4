using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourAvailabilityTests
{
    private static readonly Location Place = new(45.2551, 19.8452);
    private static readonly Availability Summer = new([new Season(6, 1, 8, 31)], [], false);

    [Fact]
    public void Mark_of_a_key_point_cannot_change_after_publishing()
    {
        var tour = CreatePublishedTour();
        var keyPoint = tour.KeyPoints[0];

        var marking = () => tour.MarkAsSecondary(keyPoint.Id);

        marking.Should().Throw<DomainException>();
        keyPoint.IsSecondary.Should().BeFalse();
    }

    [Fact]
    public void Secondary_key_point_cannot_become_essential_after_publishing()
    {
        var tour = CreatePublishedTour();
        var keyPoint = tour.KeyPoints[1];

        var marking = () => tour.MarkAsEssential(keyPoint.Id);

        marking.Should().Throw<DomainException>();
        keyPoint.IsSecondary.Should().BeTrue();
    }

    [Fact]
    public void Closing_a_place_until_further_notice_keeps_its_season_and_opening_hours()
    {
        var tour = CreatePublishedTour();
        var season = new Season(6, 1, 8, 31);
        var hours = new OpeningHours(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0));
        tour.AddAlternative(tour.KeyPoints[0].Id, "Park", Place, "Priča o parku.");
        var alternative = tour.KeyPoints[0].Alternatives[^1];
        tour.ChangeAlternativeAvailability(tour.KeyPoints[0].Id, alternative.Id, new Availability([season], [hours], false));

        tour.CloseTemporarily(alternative.Id);

        alternative.Availability.IsTemporarilyClosed.Should().BeTrue();
        alternative.Availability.Seasons.Should().Equal(season);
        alternative.Availability.OpeningHours.Should().Equal(hours);
        tour.KeyPoints[0].Availability.IsTemporarilyClosed.Should().BeFalse();
    }

    [Fact]
    public void Alternative_added_after_publishing_has_the_lowest_priority()
    {
        var tour = CreatePublishedTour();

        tour.AddAlternative(tour.KeyPoints[0].Id, "Kej", Place, "Priča o keju.");

        NamesOfAlternatives(tour).Should().Equal("Park", "Muzej", "Galerija", "Kej");
    }

    [Fact]
    public void Alternative_cannot_be_changed_after_publishing()
    {
        var tour = CreatePublishedTour();
        var keyPoint = tour.KeyPoints[0];

        var changing = () => tour.ChangeAlternative(keyPoint.Id, keyPoint.Alternatives[0].Id, "Kej", Place, "Priča o keju.");

        changing.Should().Throw<DomainException>();
        NamesOfAlternatives(tour).Should().Equal("Park", "Muzej", "Galerija");
    }

    [Fact]
    public void Alternative_cannot_be_moved_after_publishing()
    {
        var tour = CreatePublishedTour();
        var keyPoint = tour.KeyPoints[0];

        var moving = () => tour.MoveAlternative(keyPoint.Id, keyPoint.Alternatives[0].Id, 2);

        moving.Should().Throw<DomainException>();
        NamesOfAlternatives(tour).Should().Equal("Park", "Muzej", "Galerija");
    }

    [Fact]
    public void Alternative_cannot_be_removed_after_publishing()
    {
        var tour = CreatePublishedTour();
        var keyPoint = tour.KeyPoints[0];

        var removal = () => tour.RemoveAlternative(keyPoint.Id, keyPoint.Alternatives[0].Id);

        removal.Should().Throw<DomainException>();
        NamesOfAlternatives(tour).Should().Equal("Park", "Muzej", "Galerija");
    }

    [Fact]
    public void Conditions_of_a_key_point_can_change_after_publishing()
    {
        var tour = CreatePublishedTour();
        var keyPoint = tour.KeyPoints[0];

        tour.ChangeAvailability(keyPoint.Id, Summer);

        keyPoint.Availability.Should().Be(Summer);
    }

    [Fact]
    public void Conditions_of_an_alternative_can_change_after_publishing()
    {
        var tour = CreatePublishedTour();
        var keyPoint = tour.KeyPoints[0];

        tour.ChangeAlternativeAvailability(keyPoint.Id, keyPoint.Alternatives[1].Id, Summer);

        keyPoint.Alternatives[1].Availability.Should().Be(Summer);
    }

    [Fact]
    public void Conditions_can_change_after_archiving()
    {
        var tour = CreatePublishedTour();
        tour.Archive();
        var keyPoint = tour.KeyPoints[0];

        tour.ChangeAvailability(keyPoint.Id, Summer);

        keyPoint.Availability.Should().Be(Summer);
    }

    [Fact]
    public void Alternative_added_after_archiving_has_the_lowest_priority()
    {
        var tour = CreatePublishedTour();
        tour.Archive();

        tour.AddAlternative(tour.KeyPoints[0].Id, "Kej", Place, "Priča o keju.");

        NamesOfAlternatives(tour).Should().Equal("Park", "Muzej", "Galerija", "Kej");
    }

    [Theory]
    [InlineData(" ", "Priča o keju.")]
    [InlineData("Kej", " ")]
    public void Alternative_must_have_a_name_and_a_story(string name, string story)
    {
        var tour = CreateDraftTour();

        var adding = () => tour.AddAlternative(tour.KeyPoints[0].Id, name, Place, story);

        adding.Should().Throw<DomainException>();
        NamesOfAlternatives(tour).Should().Equal("Park", "Muzej", "Galerija");
    }

    [Theory]
    [InlineData(0, 3, new[] { "Muzej", "Galerija", "Park" })]
    [InlineData(2, 1, new[] { "Galerija", "Park", "Muzej" })]
    [InlineData(1, 2, new[] { "Park", "Muzej", "Galerija" })]
    public void Moved_alternative_changes_priority_and_the_others_keep_their_order(int index, int position, string[] expected)
    {
        var tour = CreateDraftTour();
        var keyPoint = tour.KeyPoints[0];

        tour.MoveAlternative(keyPoint.Id, keyPoint.Alternatives[index].Id, position);

        NamesOfAlternatives(tour).Should().Equal(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Alternative_cannot_move_outside_the_list(int position)
    {
        var tour = CreateDraftTour();
        var keyPoint = tour.KeyPoints[0];

        var moving = () => tour.MoveAlternative(keyPoint.Id, keyPoint.Alternatives[0].Id, position);

        moving.Should().Throw<DomainException>();
        NamesOfAlternatives(tour).Should().Equal("Park", "Muzej", "Galerija");
    }

    [Fact]
    public void Edited_key_point_keeps_its_conditions_mark_and_alternatives()
    {
        var tour = CreateDraftTour();
        var keyPoint = tour.KeyPoints[0];
        tour.ChangeAvailability(keyPoint.Id, Summer);
        tour.MarkAsSecondary(keyPoint.Id);

        tour.UpdateKeyPoint(keyPoint.Id, new KeyPoint("Glavni trg", "Nov opis.", "/images/nova.jpg", null, Place, true), 1);

        keyPoint.Availability.Should().Be(Summer);
        keyPoint.IsSecondary.Should().BeTrue();
        NamesOfAlternatives(tour).Should().Equal("Park", "Muzej", "Galerija");
    }

    private static IEnumerable<string> NamesOfAlternatives(Tour tour) =>
        tour.KeyPoints[0].Alternatives.Select(alternative => alternative.Name);

    // The first key point is essential and has three alternatives; the second one is secondary.
    private static Tour CreateDraftTour()
    {
        var tour = new Tour(Guid.NewGuid(), "Šetnja gradom", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Trg slobode", "Opis tačke.", "/images/trg.jpg", null, Place, true), 0);
        tour.AddKeyPoint(new KeyPoint("Tvrđava", "Opis tačke.", "/images/tvrdjava.jpg", null, Place, true), 1);
        tour.AddAlternative(tour.KeyPoints[0].Id, "Park", Place, "Priča o parku.");
        tour.AddAlternative(tour.KeyPoints[0].Id, "Muzej", Place, "Priča o muzeju.");
        tour.AddAlternative(tour.KeyPoints[0].Id, "Galerija", Place, "Priča o galeriji.");
        tour.MarkAsSecondary(tour.KeyPoints[1].Id);
        return tour;
    }

    private static Tour CreatePublishedTour()
    {
        var tour = CreateDraftTour();
        tour.Publish(new TourPricing(TourPricingType.Free, null), []);
        return tour;
    }
}
