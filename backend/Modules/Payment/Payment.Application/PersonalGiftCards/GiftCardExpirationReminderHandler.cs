using Jobs.Contracts;
using Notifications.Contracts;
using Payment.Application.GiftCards;
using Payment.Domain.GiftCards;

namespace Payment.Application.PersonalGiftCards;

// Runs once a day and reminds every recipient whose valid card expires soon. A card that already has a reminder
// is not loaded again, so a repeated run sends no duplicate, and a card skipped on a missed day is caught next time.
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
        var reminded = giftCards.Where(giftCard => giftCard.RemindOfExpiration(now)).ToList();
        await _unitOfWork.SaveChangesAsync();

        foreach (var giftCard in reminded)
        {
            await _notificationsApi.SendAsync(giftCard.RecipientId, NotificationType.Payment,
                "Poklon kartica uskoro ističe",
                $"Vaša poklon kartica od {giftCard.Amount} EC ističe {giftCard.ValidUntil:dd.MM.yyyy.} "
                    + "Iskoristite je dok još važi.",
                "/payment/gift-cards");
        }
    }
}
