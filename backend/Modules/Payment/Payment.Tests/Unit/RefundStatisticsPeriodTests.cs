using FluentAssertions;
using Payment.Domain.Refunds;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class RefundStatisticsPeriodTests
{
    [Fact]
    public void A_leap_year_includes_all_366_days()
    {
        var period = new RefundStatisticsPeriod(new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31));

        period.FromUtc.Should().Be(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        period.UntilUtc.Should().Be(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    public void Reversed_or_overlong_periods_are_rejected(int days)
    {
        var from = new DateOnly(2024, 1, 1);
        var create = () => new RefundStatisticsPeriod(from, from.AddDays(days));

        create.Should().Throw<DomainException>();
    }
}
