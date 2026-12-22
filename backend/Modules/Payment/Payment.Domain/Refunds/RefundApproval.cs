using Payment.Domain.Purchases;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Refunds;

public sealed class RefundApproval
{
    public void Approve(RefundRequest request, Purchase purchase, Wallet wallet, Guid administratorId,
        string explanation, bool? tourStarted, DateTime now)
    {
        request.EnsureCanDecide(now);
        if (request.PurchaseId != purchase.Id || request.BuyerId != purchase.UserId || wallet.UserId != request.BuyerId)
            throw new DomainException("Zahtev, kupovina i novcanik moraju pripadati istom kupcu.");
        if (request.Reason == RefundReason.PersonalCircumstances && tourStarted != false)
            throw new DomainException(tourStarted is null ? "Provera pocetka ture trenutno nije dostupna."
                : "Kupac je zapoceo turu; kontaktirajte ga radi razjasnjenja. Povracaj po licnim okolnostima nije moguc.");
        var item = purchase.GetItemForRefund(request.BuyerId, request.PurchaseItemId);
        request.RecordDecision(administratorId, RefundStatus.Approved, explanation, now);
        wallet.Refund(request.Id, purchase.Id, item.Id, item.EntityId, item.Price, administratorId, now);
        purchase.RefundItem(request.BuyerId, item.Id);
    }
}
