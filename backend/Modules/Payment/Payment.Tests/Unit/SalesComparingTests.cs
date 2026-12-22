using FluentAssertions;
using Payment.Domain.Discounts;
using Payment.Domain.Products;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class SalesComparingTests
{
    private static readonly DateOnly FirstDay = new(2026, 12, 9);
    private static readonly DateTime Start = new(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc);
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void Sales_are_split_at_midnight_and_those_outside_both_periods_are_not_counted()
    {
        var product = CreateProduct(FirstDay.AddDays(-100));
        var discount = Plan(product, 3);
        DateTime[] saleTimes =
        [
            Start.AddDays(-3).AddSeconds(-1),
            Start.AddDays(-3),
            Start.AddSeconds(-1),
            Start,
            Start.AddDays(1),
            Start.AddDays(3).AddSeconds(-1),
            Start.AddDays(3)
        ];

        var comparison = new SalesComparing().Compare(discount, product, saleTimes);

        comparison.Before.Should().Be(new PeriodSales(2, 3));
        comparison.During.Should().Be(new PeriodSales(3, 3));
    }

    [Fact]
    public void A_discount_ended_early_is_compared_by_the_days_it_really_lasted_with_the_last_one_whole()
    {
        var product = CreateProduct(FirstDay.AddDays(-100));
        var discount = Plan(product, 10);
        discount.EndEarly(OwnerId, Start.AddDays(5).AddHours(8));
        DateTime[] saleTimes =
        [
            Start.AddDays(-6).AddSeconds(-1),
            Start.AddDays(-6),
            Start.AddDays(5).AddHours(20),
            Start.AddDays(6)
        ];

        var comparison = new SalesComparing().Compare(discount, product, saleTimes);

        comparison.Before.Should().Be(new PeriodSales(1, 6));
        comparison.During.Should().Be(new PeriodSales(1, 6));
    }

    [Fact]
    public void Days_before_the_product_was_offered_do_not_lower_its_average()
    {
        var product = CreateProduct(FirstDay.AddDays(-4));
        var discount = Plan(product, 6);
        DateTime[] saleTimes =
        [
            Start.AddDays(-4),
            Start.AddDays(-1),
            Start,
            Start.AddDays(1),
            Start.AddDays(2)
        ];

        var comparison = new SalesComparing().Compare(discount, product, saleTimes);

        comparison.Before!.DayCount.Should().Be(4);
        comparison.Before.AveragePerDay.Should().Be(0.5m);
        comparison.During.AveragePerDay.Should().Be(0.5m);
        comparison.AverageChange.Should().Be(0);
    }

    [Fact]
    public void A_product_offered_since_the_first_day_of_the_discount_has_no_comparison()
    {
        var product = CreateProduct(FirstDay);
        var discount = Plan(product, 6);

        var comparison = new SalesComparing().Compare(discount, product, [Start]);

        comparison.Before.Should().BeNull();
        comparison.AverageChange.Should().BeNull();
        comparison.During.Should().Be(new PeriodSales(1, 6));
    }

    private static Product CreateProduct(DateOnly offeredSince) =>
        new(Guid.NewGuid(), "Resource", OwnerId, 10, offeredSince);

    private static Discount Plan(Product product, int days) => new DiscountPlanning().Plan(OwnerId, [product], [],
        [product.Id], 10, new DiscountPeriod(FirstDay, FirstDay.AddDays(days - 1)), Start);
}
