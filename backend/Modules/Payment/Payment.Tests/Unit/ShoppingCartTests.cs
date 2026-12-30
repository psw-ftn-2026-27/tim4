using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.Discounts;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class ShoppingCartTests
{
    [Fact]
    public void An_author_cannot_add_their_own_product()
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        var product = new Product(Guid.NewGuid(), "Resource", cart.UserId, 10);

        var add = () => cart.Add(product, [], Now);

        add.Should().Throw<DomainException>();
        cart.Items.Should().BeEmpty();
        cart.Total.Should().Be(0);
    }

    [Fact]
    public void Preparing_checkout_refreshes_a_changed_product_price()
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        var product = Product(10);
        cart.Add(product, [], Now);
        product.ChangePrice(product.OwnerId, 20);

        cart.PrepareCheckout([product], [], Now);

        cart.Items.Should().ContainSingle().Which.Price.Should().Be(20);
        cart.Total.Should().Be(20);
    }

    [Fact]
    public void The_cart_total_tracks_added_and_removed_items()
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        var first = Product(30);
        cart.Add(first, [], Now);
        cart.Add(Product(20), [], Now);

        cart.Remove(cart.Items.Single(item => item.ProductId == first.Id).Id);

        cart.Total.Should().Be(20);
        cart.Items.Should().ContainSingle();
    }

    [Fact]
    public void Adding_a_duplicate_keeps_the_cart_and_total_unchanged()
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        var product = Product(30);
        cart.Add(product, [], Now);

        var add = () => cart.Add(product, [], Now);

        add.Should().Throw<DomainException>();
        cart.Items.Should().ContainSingle();
        cart.Total.Should().Be(30);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Changing_items_invalidates_the_prepared_checkout(bool addItem)
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        var product = Product(30);
        cart.Add(product, [], Now);
        var checkout = cart.PrepareCheckout([product], [], Now);

        if (addItem) cart.Add(Product(20), [], Now);
        else cart.Remove(cart.Items.Single().Id);

        cart.CheckoutId.Should().BeNull();
        var confirm = () => cart.EnsureCheckout(checkout);
        confirm.Should().Throw<DomainException>();
    }

    [Fact]
    public void An_empty_cart_cannot_be_prepared_for_payment()
    {
        var cart = new ShoppingCart(Guid.NewGuid());

        var prepare = () => cart.PrepareCheckout([], [], Now);

        prepare.Should().Throw<DomainException>();
        cart.CheckoutId.Should().BeNull();
    }

    [Fact]
    public void A_total_beyond_the_supported_balance_is_rejected_without_adding_the_item()
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.Add(Product(long.MaxValue), [], Now);

        var add = () => cart.Add(Product(1), [], Now);

        add.Should().Throw<DomainException>();
        cart.Total.Should().Be(long.MaxValue);
        cart.Items.Should().ContainSingle();
    }

    [Fact]
    public void A_second_coupon_replaces_the_first_and_the_price_to_pay_follows_it()
    {
        var product = Product(100);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.Add(product, [], Now);
        var checkout = cart.PrepareCheckout([product], [], Now);
        var purchasing = new Purchasing();
        purchasing.ApplyCoupon(cart, checkout, Coupon(product, 10), [], Today);
        var second = Coupon(product, 30);

        purchasing.ApplyCoupon(cart, checkout, second, [], Today);

        cart.AppliedCoupon!.CouponId.Should().Be(second.Id);
        cart.AppliedCoupon.Discount.Should().Be(30);
        cart.TotalToPay.Should().Be(70);
    }

    [Fact]
    public void Adding_an_item_removes_the_applied_coupon()
    {
        var cart = CartWithCoupon();

        cart.Add(Product(20), [], Now);

        cart.AppliedCoupon.Should().BeNull();
        cart.TotalToPay.Should().Be(cart.Total);
    }

    [Fact]
    public void Removing_an_item_removes_the_applied_coupon()
    {
        var cart = CartWithCoupon();

        cart.Remove(cart.Items.Single().Id);

        cart.AppliedCoupon.Should().BeNull();
        cart.TotalToPay.Should().Be(cart.Total);
    }

    [Theory]
    [InlineData(-1, 0, 80)]
    [InlineData(0, 1, 100)]
    public void An_active_discount_lowers_the_price_and_total_and_its_end_brings_the_regular_price_back(
        int daysToAdding, int daysToUpdate, long expectedPrice)
    {
        var product = Product(100);
        var discount = DiscountToday(product, 20);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.Add(product, [discount], Now.AddDays(daysToAdding));

        cart.UpdateDiscounts([discount], Now.AddDays(daysToUpdate));

        cart.Items.Single().Price.Should().Be(expectedPrice);
        cart.Total.Should().Be(expectedPrice);
    }

    [Fact]
    public void Updating_the_discounts_again_does_not_lower_the_price_twice()
    {
        var product = Product(100);
        var discount = DiscountToday(product, 20);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.Add(product, [], Now);
        cart.UpdateDiscounts([discount], Now);

        cart.UpdateDiscounts([discount], Now);

        cart.Total.Should().Be(80);
    }

    [Fact]
    public void A_discount_on_one_item_reports_only_that_item_and_not_the_item_whose_price_stayed()
    {
        var discounted = Product(100);
        var other = Product(50);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.Add(discounted, [], Now);
        cart.Add(other, [], Now);

        var cheaperItems = cart.UpdateDiscounts([DiscountToday(discounted, 20)], Now);

        cheaperItems.Should().ContainSingle().Which.ProductId.Should().Be(discounted.Id);
    }

    [Fact]
    public void Recalculating_with_the_same_active_discount_reports_no_item_so_a_repeated_job_sends_no_duplicate()
    {
        var product = Product(100);
        var discount = DiscountToday(product, 20);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.Add(product, [], Now);
        cart.UpdateDiscounts([discount], Now);

        var cheaperItems = cart.UpdateDiscounts([discount], Now);

        cheaperItems.Should().BeEmpty();
    }

    [Fact]
    public void The_coupon_and_the_prepared_checkout_stay_when_the_price_changes_and_the_coupon_follows_the_new_price()
    {
        var product = Product(100);
        var other = Product(50);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.Add(product, [], Now);
        cart.Add(other, [], Now);
        var checkout = cart.PrepareCheckout([product, other], [], Now);
        var coupon = Coupon(product, 10);
        new Purchasing().ApplyCoupon(cart, checkout, coupon, [], Today);

        cart.UpdateDiscounts([DiscountToday(product, 20)], Now);

        cart.CheckoutId.Should().Be(checkout);
        cart.AppliedCoupon!.CouponId.Should().Be(coupon.Id);
        cart.AppliedCoupon.Discount.Should().Be(8);
        cart.TotalToPay.Should().Be(122);
    }

    private static ShoppingCart CartWithCoupon()
    {
        var product = Product(100);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.Add(product, [], Now);
        var checkout = cart.PrepareCheckout([product], [], Now);
        new Purchasing().ApplyCoupon(cart, checkout, Coupon(product, 10), [], Today);
        return cart;
    }

    private static readonly DateOnly Today = new(2026, 11, 18);
    private static readonly DateTime Now = Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    private static Coupon Coupon(Product product, int discountPercent) => new CouponIssuing()
        .Issue(product.OwnerId, [product], product.Id, discountPercent, Today, Now);

    private static Discount DiscountToday(Product product, int percent) => new DiscountPlanning()
        .Plan(product.OwnerId, [product], [], [product.Id], percent, new DiscountPeriod(Today, Today), Now);

    private static Product Product(long price) => new(Guid.NewGuid(), "Resource", Guid.NewGuid(), price);
}
