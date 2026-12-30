using System.Globalization;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class DepartureTests
{
    private static readonly DateTime Now = At("2026-07-04T10:00:30");

    [Theory]
    [InlineData("2026-07-04T10:00")]
    [InlineData("2031-07-04T10:00")]
    public void Departure_can_be_from_the_current_minute_to_five_years_ahead(string moment)
    {
        var departure = new Departure(At(moment), TransportMode.Walking, Now);

        departure.Moment.Should().Be(At(moment));
    }

    [Theory]
    [InlineData("2026-07-04T09:59", TransportMode.Walking)]
    [InlineData("2031-07-04T10:01", TransportMode.Walking)]
    [InlineData("9999-12-31T23:30", TransportMode.Walking)]
    [InlineData("2026-07-04T10:00", null)]
    public void Departure_cannot_be_in_the_past_too_distant_or_without_a_transport(string moment, TransportMode? transport)
    {
        var creating = () => new Departure(At(moment), transport, Now);

        creating.Should().Throw<DomainException>();
    }

    private static DateTime At(string moment) =>
        DateTime.Parse(moment, CultureInfo.InvariantCulture);
}
