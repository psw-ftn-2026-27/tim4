namespace Payment.Domain.Refunds;

public static class RefundPolicy
{
    public static DateTime RequestDeadline(DateTime purchasedAt) => purchasedAt.AddDays(7);

    public static DateTime ResponseDeadline(DateTime purchaseDeadline, DateTime? lastQuestionAt)
    {
        var replyBy = lastQuestionAt?.AddHours(24);
        return replyBy > purchaseDeadline ? replyBy.Value : purchaseDeadline;
    }

    public static bool BlocksRequest(RefundStatus status) => status != RefundStatus.Rejected;

    public static string? UnavailableReason(DateTime purchasedAt, long paid, bool refunded,
        bool hasBlockingRequest, DateTime now)
    {
        if (refunded) return "Stavka je već refundirana.";
        if (paid <= 0) return "Za stavku bez plaćenih EC nije moguć povraćaj.";
        if (now < purchasedAt || now > RequestDeadline(purchasedAt))
            return "Rok od sedam dana za podnošenje zahteva je istekao.";
        return hasBlockingRequest ? "Za ovu stavku već postoji zahtev na čekanju ili odobren povraćaj." : null;
    }
}
