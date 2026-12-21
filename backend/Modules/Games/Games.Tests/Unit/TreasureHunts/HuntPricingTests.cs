using FluentAssertions;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public sealed class HuntPricingTests
{
    [Theory]
    [InlineData(HuntPricingType.Paid, null)]
    [InlineData(HuntPricingType.Paid, 0L)]
    [InlineData(HuntPricingType.Paid, -100L)]
    [InlineData(HuntPricingType.Free, 500L)]
    [InlineData(HuntPricingType.Free, 0L)]
    [InlineData(null, null)]
    public void Paid_hunt_without_a_positive_amount_and_free_hunt_with_an_amount_cannot_be_priced(
        HuntPricingType? type, long? amount)
    {
        var pricing = () => new HuntPricing(type, amount);

        pricing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(HuntPricingType.Paid, 500L, true)]
    [InlineData(HuntPricingType.Free, null, false)]
    public void Only_a_paid_hunt_becomes_a_product(HuntPricingType type, long? amount, bool expected)
    {
        var pricing = new HuntPricing(type, amount);

        pricing.IsPaid().Should().Be(expected);
    }
}
