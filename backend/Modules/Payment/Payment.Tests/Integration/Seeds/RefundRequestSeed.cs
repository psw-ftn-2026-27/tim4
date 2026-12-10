using Payment.Domain.Refunds;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class RefundRequestSeed
{
    public static readonly RefundRequest Pending;
    public static readonly RefundRequest Rejected;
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
        All = [Pending, Rejected];
    }
}
