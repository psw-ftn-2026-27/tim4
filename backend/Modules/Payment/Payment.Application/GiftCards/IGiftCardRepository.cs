using Payment.Domain.GiftCards;

namespace Payment.Application.GiftCards;

public interface IGiftCardRepository
{
    Task<GiftCard?> GetByIdAsync(Guid id);
    Task<List<GiftCard>> GetUnredeemedByRecipientAsync(Guid recipientId, DateOnly today);
    Task<List<GiftCard>> GetExpiringWithoutReminderAsync(DateOnly today, DateOnly lastValidUntil);
    void Add(GiftCard giftCard);
}
