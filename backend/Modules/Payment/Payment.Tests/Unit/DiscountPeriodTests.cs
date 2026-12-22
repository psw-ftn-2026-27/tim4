using FluentAssertions;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class DiscountPeriodTests
{
    private static readonly DateOnly FirstDay = new(2026, 12, 25);

    [Fact]
    public void A_period_of_fourteen_days_is_accepted()
    {
        var period = new DiscountPeriod(FirstDay, FirstDay.AddDays(13));

        period.LastDay.Should().Be(new DateOnly(2027, 1, 7));
    }

    [Theory]
    [InlineData(14)]
    [InlineData(-1)]
    public void A_period_of_fifteen_days_or_one_that_ends_before_it_starts_is_rejected(int daysToLastDay)
    {
        var create = () => new DiscountPeriod(FirstDay, FirstDay.AddDays(daysToLastDay));

        create.Should().Throw<DomainException>();
    }
}
