using FluentAssertions;
using Payment.Domain.Discounts;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class DiscountPlanningTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 23, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void A_discount_can_start_today_and_is_active_at_once()
    {
        var discount = Plan(CreateProduct(OwnerId), Today, Today);

        discount.StatusAt(Now).Should().Be(DiscountStatus.Active);
    }

    [Fact]
    public void A_discount_cannot_start_yesterday()
    {
        var plan = () => Plan(CreateProduct(OwnerId), Today.AddDays(-1), Today.AddDays(1));

        plan.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void A_percent_outside_one_to_ninety_nine_is_rejected(int percent)
    {
        var product = CreateProduct(OwnerId);

        var plan = () => new DiscountPlanning().Plan(OwnerId, [product], [], [product.Id], percent,
            new DiscountPeriod(Today, Today), Now);

        plan.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void A_percent_at_the_bounds_is_accepted(int percent)
    {
        var product = CreateProduct(OwnerId);

        var discount = new DiscountPlanning().Plan(OwnerId, [product], [], [product.Id], percent,
            new DiscountPeriod(Today, Today), Now);

        discount.Percent.Should().Be(percent);
    }

    [Fact]
    public void A_discount_without_products_is_rejected()
    {
        var plan = () => new DiscountPlanning().Plan(OwnerId, [CreateProduct(OwnerId)], [], [], 10,
            new DiscountPeriod(Today, Today), Now);

        plan.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_discount_with_a_product_of_another_owner_is_rejected()
    {
        var ownProduct = CreateProduct(OwnerId);
        var otherProduct = CreateProduct(Guid.NewGuid());

        var plan = () => new DiscountPlanning().Plan(OwnerId, [ownProduct, otherProduct], [],
            [ownProduct.Id, otherProduct.Id], 10, new DiscountPeriod(Today, Today), Now);

        plan.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_discount_with_a_free_product_is_rejected()
    {
        var freeProduct = new Product(Guid.NewGuid(), "Free", OwnerId, 0);

        var plan = () => Plan(freeProduct, Today, Today);

        plan.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(9, 12)]
    [InlineData(6, 7)]
    public void Two_discounts_of_a_product_cannot_share_a_day(int firstDay, int lastDay)
    {
        var product = CreateProduct(OwnerId);
        var existing = Plan(product, Today.AddDays(5), Today.AddDays(9));

        var plan = () => Plan(product, Today.AddDays(firstDay), Today.AddDays(lastDay), existing);

        plan.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_discount_that_starts_the_day_after_another_ends_is_accepted()
    {
        var product = CreateProduct(OwnerId);
        var existing = Plan(product, Today, Today.AddDays(4));

        var plan = () => Plan(product, Today.AddDays(5), Today.AddDays(9), existing);

        plan.Should().NotThrow();
    }

    [Fact]
    public void Discounts_of_different_products_can_share_days()
    {
        var existing = Plan(CreateProduct(OwnerId), Today, Today.AddDays(4));

        var plan = () => Plan(CreateProduct(OwnerId), Today, Today.AddDays(4), existing);

        plan.Should().NotThrow();
    }

    [Fact]
    public void A_changed_discount_does_not_collide_with_its_own_period()
    {
        var product = CreateProduct(OwnerId);
        var discount = Plan(product, Today.AddDays(5), Today.AddDays(9));
        var period = new DiscountPeriod(Today.AddDays(6), Today.AddDays(10));

        new DiscountPlanning().PlanChange(discount, OwnerId, [product], [discount], [product.Id], 30, period, Now);

        discount.Period.Should().Be(period);
        discount.Percent.Should().Be(30);
    }

    [Fact]
    public void A_changed_discount_cannot_share_a_day_with_another_discount_of_its_product()
    {
        var product = CreateProduct(OwnerId);
        var existing = Plan(product, Today, Today.AddDays(4));
        var discount = Plan(product, Today.AddDays(5), Today.AddDays(9), existing);

        var change = () => new DiscountPlanning().PlanChange(discount, OwnerId, [product], [existing, discount],
            [product.Id], 10, new DiscountPeriod(Today.AddDays(4), Today.AddDays(9)), Now);

        change.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_discount_ended_early_frees_its_products_from_the_next_day()
    {
        var product = CreateProduct(OwnerId);
        var ended = Plan(product, Today, Today.AddDays(9));
        ended.EndEarly(OwnerId, Now);

        var plan = () => Plan(product, Today.AddDays(1), Today.AddDays(5), ended);

        plan.Should().NotThrow();
    }

    [Fact]
    public void A_discount_ended_early_keeps_its_products_through_the_day_it_ended()
    {
        var product = CreateProduct(OwnerId);
        var ended = Plan(product, Today, Today.AddDays(9));
        ended.EndEarly(OwnerId, Now);

        var plan = () => Plan(product, Today, Today.AddDays(5), ended);

        plan.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_discount_that_has_started_cannot_be_changed()
    {
        var product = CreateProduct(OwnerId);
        var discount = Plan(product, Today, Today.AddDays(4));

        var change = () => new DiscountPlanning().PlanChange(discount, OwnerId, [product], [discount],
            [product.Id], 30, new DiscountPeriod(Today.AddDays(1), Today.AddDays(4)), Now);

        change.Should().Throw<DomainException>();
    }

    [Fact]
    public void Another_owner_cannot_change_a_discount()
    {
        var discount = Plan(CreateProduct(OwnerId), Today.AddDays(5), Today.AddDays(9));
        var otherOwnerId = Guid.NewGuid();
        var otherProduct = CreateProduct(otherOwnerId);

        var change = () => new DiscountPlanning().PlanChange(discount, otherOwnerId, [otherProduct], [],
            [otherProduct.Id], 30, new DiscountPeriod(Today.AddDays(5), Today.AddDays(9)), Now);

        change.Should().Throw<DomainException>();
    }

    [Fact]
    public void Planning_a_discount_changes_the_version_of_its_products_only()
    {
        var product = CreateProduct(OwnerId);
        var otherProduct = CreateProduct(OwnerId);
        var version = product.Version;
        var otherVersion = otherProduct.Version;

        new DiscountPlanning().Plan(OwnerId, [product, otherProduct], [], [product.Id], 10,
            new DiscountPeriod(Today, Today.AddDays(4)), Now);

        product.Version.Should().NotBe(version);
        otherProduct.Version.Should().Be(otherVersion);
    }

    [Fact]
    public void Changing_a_discount_changes_the_version_of_its_previous_and_new_products()
    {
        var previousProduct = CreateProduct(OwnerId);
        var newProduct = CreateProduct(OwnerId);
        var discount = Plan(previousProduct, Today.AddDays(5), Today.AddDays(9));
        var previousVersion = previousProduct.Version;
        var newVersion = newProduct.Version;

        new DiscountPlanning().PlanChange(discount, OwnerId, [previousProduct, newProduct], [discount],
            [newProduct.Id], 10, new DiscountPeriod(Today.AddDays(5), Today.AddDays(9)), Now);

        previousProduct.Version.Should().NotBe(previousVersion);
        newProduct.Version.Should().NotBe(newVersion);
    }

    private static Product CreateProduct(Guid ownerId) => new(Guid.NewGuid(), "Resource", ownerId, 10);

    private static Discount Plan(Product product, DateOnly firstDay, DateOnly lastDay, params Discount[] existing) =>
        new DiscountPlanning().Plan(OwnerId, [product], existing, [product.Id], 10,
            new DiscountPeriod(firstDay, lastDay), Now);
}
