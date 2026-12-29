using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class AvailabilityTests
{
    // July 4, 2026 is a Saturday, the only day with opening hours.
    [Theory]
    [InlineData("2026-07-04T10:00", true)]
    [InlineData("2026-07-04T09:00", true)]
    [InlineData("2026-07-04T08:59", false)]
    [InlineData("2026-07-04T17:01", false)]
    [InlineData("2026-07-05T10:00", false)]
    [InlineData("2026-10-03T10:00", false)]
    public void Place_is_open_only_in_season_and_in_opening_hours(string moment, bool isOpen)
    {
        var availability = new Availability(
            [new Season(5, 1, 9, 30)],
            [new OpeningHours(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(17, 0))],
            false);

        var result = availability.IsOpenAt(At(moment));

        result.Should().Be(isOpen);
    }

    [Theory]
    [InlineData("2026-12-20T12:00", true)]
    [InlineData("2027-01-10T12:00", true)]
    [InlineData("2026-12-01T12:00", true)]
    [InlineData("2027-02-15T12:00", true)]
    [InlineData("2026-11-30T12:00", false)]
    [InlineData("2027-02-16T12:00", false)]
    public void Season_over_new_year_lasts_from_december_to_february(string moment, bool isOpen)
    {
        var availability = new Availability([new Season(12, 1, 2, 15)], [], false);

        var result = availability.IsOpenAt(At(moment));

        result.Should().Be(isOpen);
    }

    [Theory]
    [InlineData("2026-06-15T12:00", true)]
    [InlineData("2026-12-20T12:00", true)]
    [InlineData("2027-01-10T12:00", true)]
    [InlineData("2026-10-15T12:00", false)]
    [InlineData("2027-03-15T12:00", false)]
    public void Place_with_two_seasons_is_open_in_both_and_closed_between_them(string moment, bool isOpen)
    {
        var availability = new Availability([new Season(5, 1, 8, 31), new Season(12, 1, 1, 31)], [], false);

        var result = availability.IsOpenAt(At(moment));

        result.Should().Be(isOpen);
    }

    // The first season lasts from May 1 to August 31.
    [Theory]
    [InlineData(8, 31, 10, 1)]
    [InlineData(6, 1, 6, 30)]
    [InlineData(11, 1, 5, 1)]
    [InlineData(4, 1, 9, 30)]
    public void Seasons_cannot_overlap(int startMonth, int startDay, int endMonth, int endDay)
    {
        var second = new Season(startMonth, startDay, endMonth, endDay);

        var creation = () => new Availability([new Season(5, 1, 8, 31), second], [], false);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Season_can_start_the_day_after_another_one_ends()
    {
        var availability = new Availability([new Season(5, 1, 8, 31), new Season(9, 1, 4, 30)], [], false);

        availability.Seasons.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("2026-01-01T00:00")]
    [InlineData("2026-07-04T23:59")]
    public void Place_without_conditions_is_always_open(string moment)
    {
        var availability = new Availability([], [], false);

        var result = availability.IsOpenAt(At(moment));

        result.Should().BeTrue();
    }

    // Friday July 3, 2026 from 18:00 to 02:00 is the only night of the week with opening hours.
    [Theory]
    [InlineData("2026-07-03T17:59", false)]
    [InlineData("2026-07-03T23:00", true)]
    [InlineData("2026-07-04T02:00", true)]
    [InlineData("2026-07-04T02:01", false)]
    [InlineData("2026-07-04T19:00", false)]
    [InlineData("2026-07-03T01:00", false)]
    public void Hours_past_midnight_last_until_the_next_day(string moment, bool isOpen)
    {
        var availability = new Availability([], [new OpeningHours(DayOfWeek.Friday, new TimeOnly(18, 0), new TimeOnly(2, 0))], false);

        var result = availability.IsOpenAt(At(moment));

        result.Should().Be(isOpen);
    }

    // The season lasts from July 3 to July 10, 2026, both Fridays.
    [Theory]
    [InlineData("2026-07-11T01:00", true)]
    [InlineData("2026-07-03T01:00", false)]
    public void Night_belongs_to_the_season_of_the_day_it_started_on(string moment, bool isOpen)
    {
        var availability = new Availability(
            [new Season(7, 3, 7, 10)],
            [
                new OpeningHours(DayOfWeek.Thursday, new TimeOnly(18, 0), new TimeOnly(2, 0)),
                new OpeningHours(DayOfWeek.Friday, new TimeOnly(18, 0), new TimeOnly(2, 0))
            ],
            false);

        var result = availability.IsOpenAt(At(moment));

        result.Should().Be(isOpen);
    }

    [Fact]
    public void Opening_hours_cannot_start_and_end_at_the_same_time()
    {
        var creation = () => new OpeningHours(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(9, 0));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Temporarily_closed_place_is_not_open_even_in_season_and_in_opening_hours()
    {
        var availability = new Availability(
            [new Season(5, 1, 9, 30)],
            [new OpeningHours(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(17, 0))],
            true);

        var result = availability.IsOpenAt(At("2026-07-04T10:00"));

        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(2, 30, 5, 1)]
    [InlineData(5, 1, 13, 1)]
    public void Season_must_start_and_end_on_real_days(int startMonth, int startDay, int endMonth, int endDay)
    {
        var creation = () => new Season(startMonth, startDay, endMonth, endDay);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Day_of_the_week_has_at_most_one_set_of_opening_hours()
    {
        var morning = new OpeningHours(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0));
        var evening = new OpeningHours(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(20, 0));

        var creation = () => new Availability([], [morning, evening], false);

        creation.Should().Throw<DomainException>();
    }

    private static DateTime At(string moment) =>
        DateTime.Parse(moment, System.Globalization.CultureInfo.InvariantCulture);
}
