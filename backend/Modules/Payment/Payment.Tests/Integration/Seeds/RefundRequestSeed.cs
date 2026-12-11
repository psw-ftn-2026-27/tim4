using Payment.Domain.Refunds;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class RefundRequestSeed
{
    public static readonly RefundRequest Pending;
    public static readonly RefundRequest Rejected;
    public static readonly RefundRequest Ready;
    public static readonly RefundRequest Approved;
    public static readonly RefundRequest[] All;

    static RefundRequestSeed()
    {
        var now = DateTime.UtcNow;
        Pending = new RefundRequesting().Request(PurchaseSeed.CompletedWithCoupon,
            PurchaseSeed.CompletedWithCoupon.Items[0].Id, PurchaseSeed.CouponBuyer,
            RefundReason.TechnicalProblem, "Sadrzaj se ne otvara.", [], null, now);
        Pending.AskForClarification(WellKnownUsers.Administrator, "Opisi problem detaljnije.", now);
        Rejected = new RefundRequesting().Request(PurchaseSeed.Completed, PurchaseSeed.Completed.Items[0].Id,
            PurchaseSeed.Buyer, RefundReason.ContentMismatch, "Problem sa sadrzajem.", [], null, now);
        Rejected.RecordDecision(WellKnownUsers.Administrator, RefundStatus.Rejected, "Nedovoljno podataka.", now);
        Ready = new RefundRequesting().Request(PurchaseSeed.CompletedWithGiftCard,
            PurchaseSeed.CompletedWithGiftCard.Items[1].Id, PurchaseSeed.GiftCardBuyer,
            RefundReason.ContentMismatch, "Problem sa sadrzajem ture.", [], null, now);
        Approved = new RefundRequesting().Request(PurchaseSeed.RefundedPurchase,
            PurchaseSeed.RefundedPurchase.Items[0].Id, PurchaseSeed.RefundedBuyer,
            RefundReason.TechnicalProblem, "Neispravan sadrzaj.", [], null, now);
        new RefundApproval().Approve(Approved, PurchaseSeed.RefundedPurchase, PurchaseSeed.RefundedWallet,
            WellKnownUsers.Administrator, "Odobren povracaj.", null, now);
        All = [Pending, Rejected, Ready, Approved];
    }
}
