using FluentAssertions;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class GiftCardTests
{
    [Fact]
    public void A_gift_card_is_valid_through_the_same_date_three_years_later_and_expires_the_next_day()
    {
        var giftCard = GiftCardCreatedOn(new DateTime(2026, 11, 18, 23, 30, 0, DateTimeKind.Utc));

        var lastDay = giftCard.GetStatus(new DateOnly(2029, 11, 18));
        var nextDay = giftCard.GetStatus(new DateOnly(2029, 11, 19));

        lastDay.Should().Be(GiftCardStatus.Valid);
        nextDay.Should().Be(GiftCardStatus.Expired);
    }

    [Fact]
    public void A_gift_card_created_on_a_leap_day_is_valid_through_the_last_day_of_february()
    {
        var giftCard = GiftCardCreatedOn(new DateTime(2028, 2, 29, 10, 0, 0, DateTimeKind.Utc));

        var validUntil = giftCard.ValidUntil;

        validUntil.Should().Be(new DateOnly(2031, 2, 28));
    }

    [Fact]
    public void Among_usable_gift_cards_the_one_that_expires_first_is_chosen()
    {
        var recipientId = Guid.NewGuid();
        var later = GiftCardCreatedOn(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), recipientId);
        var earlier = GiftCardCreatedOn(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), recipientId);
        var expired = GiftCardCreatedOn(new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc), recipientId);
        var someoneElses = GiftCardCreatedOn(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var chosen = GiftCard.FirstToExpire([later, expired, someoneElses, earlier], recipientId,
            new DateOnly(2026, 11, 18));

        chosen.Should().BeSameAs(earlier);
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(0, true)]
    [InlineData(31, false)]
    public void A_gift_card_gets_an_expiration_reminder_only_when_it_expires_within_thirty_days(int daysLeft,
        bool expected)
    {
        var giftCard = GiftCardCreatedOn(new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc));
        var now = giftCard.ValidUntil.AddDays(-daysLeft).ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);

        var reminded = giftCard.RemindOfExpiration(now);

        reminded.Should().Be(expected);
        giftCard.ExpirationReminderSentAt.Should().Be(expected ? now : null);
    }

    [Fact]
    public void Redeemed_and_expired_gift_cards_get_no_expiration_reminder()
    {
        var redeemed = RedeemedGiftCardCreatedOn(new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc));
        var expired = GiftCardCreatedOn(new DateTime(2025, 1, 1, 9, 0, 0, DateTimeKind.Utc));
        var now = redeemed.ValidUntil.AddDays(-10).ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);

        var reminded = new[] { redeemed, expired }.Select(giftCard => giftCard.RemindOfExpiration(now)).ToList();

        reminded.Should().Equal(false, false);
        redeemed.ExpirationReminderSentAt.Should().BeNull();
        expired.ExpirationReminderSentAt.Should().BeNull();
    }

    [Fact]
    public void A_gift_card_gets_the_expiration_reminder_only_once_and_keeps_the_first_moment()
    {
        var giftCard = GiftCardCreatedOn(new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc));
        var firstReminder = giftCard.ValidUntil.AddDays(-20).ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);
        giftCard.RemindOfExpiration(firstReminder);

        var remindedAgain = giftCard.RemindOfExpiration(firstReminder.AddDays(1));

        remindedAgain.Should().BeFalse();
        giftCard.ExpirationReminderSentAt.Should().Be(firstReminder);
    }

    private static GiftCard RedeemedGiftCardCreatedOn(DateTime now)
    {
        var giftCard = GiftCardCreatedOn(now);
        var product = new Product(Guid.NewGuid(), "Resource", Guid.NewGuid(), 30);
        var cart = new ShoppingCart(giftCard.RecipientId);
        cart.Add(product, [], now);
        var checkout = cart.PrepareCheckout([product], [], now);
        var purchasing = new Purchasing();
        purchasing.UseGiftCard(cart, checkout, [giftCard], DateOnly.FromDateTime(now));
        purchasing.Complete(cart, new Wallet(giftCard.RecipientId), checkout, null, giftCard, 0, [], now);
        return giftCard;
    }

    private static GiftCard GiftCardCreatedOn(DateTime now, Guid? recipientId = null)
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.Credit(100, Guid.NewGuid(), now);
        return new GiftCardGiving().Give(wallet, recipientId ?? Guid.NewGuid(), 50, "Poklon", now);
    }
}
