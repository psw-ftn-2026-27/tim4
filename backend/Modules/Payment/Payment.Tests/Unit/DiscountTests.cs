using FluentAssertions;
using Payment.Domain.Discounts;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class DiscountTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 23, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void A_scheduled_discount_can_be_deleted()
    {
        var discount = Plan(OwnerId);

        var delete = () => discount.EnsureCanBeDeleted(OwnerId, Now.AddDays(-1));

        delete.Should().NotThrow();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void A_discount_that_has_started_cannot_be_deleted(int daysAfterStart)
    {
        var discount = Plan(OwnerId);

        var delete = () => discount.EnsureCanBeDeleted(OwnerId, Now.AddDays(daysAfterStart));

        delete.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void An_active_discount_finishes_immediately_when_it_is_ended_early(int daysAfterStart)
    {
        var discount = Plan(OwnerId);
        var endedAt = Now.AddDays(daysAfterStart);

        discount.EndEarly(OwnerId, endedAt);

        discount.StatusAt(endedAt).Should().Be(DiscountStatus.Finished);
        discount.EndedAt.Should().Be(endedAt);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void A_scheduled_or_finished_discount_cannot_be_ended_early(int daysAfterStart)
    {
        var discount = Plan(OwnerId);

        var end = () => discount.EndEarly(OwnerId, Now.AddDays(daysAfterStart));

        end.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_discount_that_was_ended_early_cannot_be_ended_again()
    {
        var discount = Plan(OwnerId);
        discount.EndEarly(OwnerId, Now);

        var end = () => discount.EndEarly(OwnerId, Now.AddMinutes(1));

        end.Should().Throw<DomainException>();
    }

    [Fact]
    public void Another_owner_cannot_delete_a_discount()
    {
        var discount = Plan(OwnerId);

        var delete = () => discount.EnsureCanBeDeleted(Guid.NewGuid(), Now.AddDays(-1));

        delete.Should().Throw<DomainException>();
    }

    [Fact]
    public void Another_owner_cannot_end_a_discount_early()
    {
        var discount = Plan(OwnerId);

        var end = () => discount.EndEarly(Guid.NewGuid(), Now);

        end.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(4)]
    public void The_success_of_a_scheduled_or_active_discount_cannot_be_reviewed(int daysAfterStart)
    {
        var discount = Plan(OwnerId);

        var review = () => discount.EnsureCanBeReviewed(OwnerId, Now.AddDays(daysAfterStart));

        review.Should().Throw<DomainException>();
    }

    [Fact]
    public void The_success_of_an_expired_discount_can_be_reviewed()
    {
        var discount = Plan(OwnerId);

        var review = () => discount.EnsureCanBeReviewed(OwnerId, Now.AddDays(5));

        review.Should().NotThrow();
    }

    [Fact]
    public void The_success_of_a_discount_that_was_ended_early_can_be_reviewed()
    {
        var discount = Plan(OwnerId);
        discount.EndEarly(OwnerId, Now);

        var review = () => discount.EnsureCanBeReviewed(OwnerId, Now.AddMinutes(1));

        review.Should().NotThrow();
    }

    [Fact]
    public void Another_owner_cannot_review_the_success_of_a_discount()
    {
        var discount = Plan(OwnerId);

        var review = () => discount.EnsureCanBeReviewed(Guid.NewGuid(), Now.AddDays(5));

        review.Should().Throw<DomainException>();
    }

    [Fact]
    public void The_discount_amount_is_rounded_down_to_a_whole_ec()
    {
        var discount = Plan(OwnerId, 33);

        var price = discount.CalculateDiscountedPrice(250);

        price.Should().Be(168);
    }

    // Planned the day before it starts, lasting from today through the next four days.
    private static Discount Plan(Guid ownerId, int percent = 10)
    {
        var product = new Product(Guid.NewGuid(), "Resource", ownerId, 10);
        return new DiscountPlanning().Plan(ownerId, [product], [], [product.Id], percent,
            new DiscountPeriod(Today, Today.AddDays(4)), Now.AddDays(-1));
    }
}
