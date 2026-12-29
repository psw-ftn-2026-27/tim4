using Jobs.Contracts;
using Notifications.Contracts;
using Payment.Application.GiftCards;
using Payment.Domain.GiftCards;

namespace Payment.Application.PersonalGiftCards;

// Runs once a day and reminds every recipient whose valid card expires soon. A card that already has a reminder
// is not loaded again, so a repeated run sends no duplicate, and a card skipped on a missed day is caught next time.
// Each card is saved and then notified on its own, so a failed send loses at most that one reminder and a repeated
// run still reaches the cards after it.
public sealed class GiftCardExpirationReminderHandler : IRecurringJobHandler
{
    public const string ReminderKind = "payment.podsetnik-isteka-poklon-kartice";

    private readonly IGiftCardRepository _giftCards;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public GiftCardExpirationReminderHandler(IGiftCardRepository giftCards, IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _giftCards = giftCards;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public string Kind => ReminderKind;

    public TimeSpan Interval => TimeSpan.FromDays(1);

    public async Task RunAsync(string key, string payload)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var giftCards = await _giftCards.GetExpiringWithoutReminderAsync(today,
            today.AddDays(GiftCard.ExpirationReminderDays));
        foreach (var giftCard in giftCards)
        {
            if (!giftCard.RemindOfExpiration(now)) continue;
            await _unitOfWork.SaveChangesAsync();
            await _notificationsApi.SendAsync(giftCard.RecipientId, NotificationType.Payment,
                "Poklon kartica uskoro ističe",
                $"Vaša poklon kartica od {giftCard.Amount} EC ističe {giftCard.ValidUntil:dd.MM.yyyy.} "
                    + "Iskoristite je dok još važi.",
                "/payment/gift-cards");
        }
    }
}
