namespace Payment.Domain.Refunds;

public sealed record RefundStatistics(int Total, int Pending, int Approved, int Rejected,
    long ReturnedEc, double? AverageProcessingHours)
{
    public static RefundStatistics Calculate(IReadOnlyCollection<RefundObservation> requests)
    {
        var completed = requests.Where(request => request.DecidedAt.HasValue).ToList();
        return new RefundStatistics(requests.Count,
            requests.Count(request => request.Status == RefundStatus.Pending),
            requests.Count(request => request.Status == RefundStatus.Approved),
            requests.Count(request => request.Status == RefundStatus.Rejected),
            requests.Where(request => request.Status == RefundStatus.Approved).Sum(request => request.PaidAmount),
            completed.Count == 0 ? null : completed.Average(request =>
                (request.DecidedAt!.Value - request.SubmittedAt).TotalHours));
    }
}
