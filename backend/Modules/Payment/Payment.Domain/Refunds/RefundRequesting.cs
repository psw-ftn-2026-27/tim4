using Payment.Domain.Purchases;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Refunds;

public sealed class RefundRequesting
{
    public RefundRequest Request(Purchase purchase, Guid itemId, Guid buyerId, RefundReason reason,
        string description, IReadOnlyCollection<RefundRequest> previousRequests, bool? tourStarted, DateTime now)
    {
        var blocked = previousRequests.Any(request => request.PurchaseItemId == itemId
            && RefundPolicy.BlocksRequest(request.Status));
        var item = purchase.GetRefundableItem(buyerId, itemId, now, blocked);
        if (reason == RefundReason.PersonalCircumstances)
        {
            if (tourStarted is null)
                throw new DomainException("Provera pocetka ture trenutno nije dostupna. Povracaj zbog licnih okolnosti trenutno nije moguc.");
            if (tourStarted.Value)
                throw new DomainException("Povracaj zbog licnih okolnosti nije moguc nakon pocetka ture.");
        }
        return new RefundRequest(purchase.Id, item.Id, buyerId, reason, description,
            RefundPolicy.RequestDeadline(purchase.PurchasedAt), now);
    }
}
