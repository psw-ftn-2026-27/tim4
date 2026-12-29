using FluentAssertions;
using Payment.Domain.Discounts;
using Payment.Domain.PriceAlertLists;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class PriceAlertSettingTests
{
    private static readonly DateTime Now = new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);
    private static readonly Guid BuyerId = Guid.NewGuid();

    [Fact]
    public void The_owner_of_the_product_cannot_set_an_alert()
    {
        var list = new PriceAlertList(BuyerId);
        var product = new Product(Guid.NewGuid(), "Resource", BuyerId, 100);

        var set = () => new PriceAlertSetting().SetAlert(list, product, null, false, 50, Now);

        set.Should().Throw<DomainException>();
        list.Alerts.Should().BeEmpty();
    }

    [Fact]
    public void A_buyer_who_owns_the_product_cannot_set_an_alert()
    {
        var list = new PriceAlertList(BuyerId);
        var product = new Product(Guid.NewGuid(), "Resource", Guid.NewGuid(), 100);

        var set = () => new PriceAlertSetting().SetAlert(list, product, null, true, 50, Now);

        set.Should().Throw<DomainException>();
        list.Alerts.Should().BeEmpty();
    }

    [Fact]
    public void No_alert_can_be_set_for_a_product_that_is_not_on_offer()
    {
        var list = new PriceAlertList(BuyerId);

        var set = () => new PriceAlertSetting().SetAlert(list, null, null, false, 50, Now);

        set.Should().Throw<DomainException>();
        list.Alerts.Should().BeEmpty();
    }

    [Fact]
    public void The_current_price_is_the_regular_price_less_the_active_discount()
    {
        var product = new Product(Guid.NewGuid(), "Resource", Guid.NewGuid(), 99);
        var discount = new DiscountPlanning().Plan(product.OwnerId, [product], [], [product.Id], 10,
            new DiscountPeriod(Today, Today.AddDays(3)), Now);
        var setting = new PriceAlertSetting();

        var price = setting.CalculateEffectivePrice(product,
            setting.FindActiveDiscount(product, [discount], Now));

        price.Should().Be(90);
    }
}
