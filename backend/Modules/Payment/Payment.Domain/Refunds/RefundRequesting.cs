using Payment.Domain.Purchases;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Refunds;

public sealed class RefundRequesting
{
    public RefundRequest Request(Purchase purchase, Guid itemId, Guid buyerId, RefundReason reason,
        string description, IReadOnlyCollection<RefundRequest> previousRequests, bool? tourStarted, DateTime now)
    {
        var item = purchase.GetRefundableItem(buyerId, itemId, now);
        if (previousRequests.Any(request => request.PurchaseItemId == itemId && request.Status != RefundStatus.Rejected))
            throw new DomainException("Za ovu stavku vec postoji zahtev na cekanju ili odobren povracaj.");
        if (reason == RefundReason.PersonalCircumstances)
        {
            if (tourStarted is null)
                throw new DomainException("Provera pocetka ture trenutno nije dostupna. Povracaj zbog licnih okolnosti trenutno nije moguc.");
            if (tourStarted.Value)
                throw new DomainException("Povracaj zbog licnih okolnosti nije moguc nakon pocetka ture.");
        }
        return new RefundRequest(purchase.Id, item.Id, buyerId, reason, description,
            purchase.PurchasedAt.AddDays(7), now);
    }
}
