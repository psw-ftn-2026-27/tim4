using FluentAssertions;
using Payment.Domain.Refunds;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class RefundAnalyticsTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Buyer = Guid.NewGuid();
    private static readonly Guid Entity = Guid.NewGuid();

    [Fact]
    public void Statistics_include_actual_refunds_and_both_completed_decisions_in_the_average()
    {
        var requests = new[]
        {
            Request(Guid.NewGuid(), Now.AddHours(-4), RefundStatus.Approved) with { PaidAmount = 30, DecidedAt = Now.AddHours(-2) },
            Request(Guid.NewGuid(), Now.AddHours(-8), RefundStatus.Rejected) with { PaidAmount = 50, DecidedAt = Now.AddHours(-2) },
            Request(Guid.NewGuid(), Now.AddHours(-1))
        };

        var result = RefundStatistics.Calculate(requests);

        result.Should().Be(new RefundStatistics(3, 1, 1, 1, 30, 4));
    }

    [Fact]
    public void An_empty_period_has_no_average_processing_time()
    {
        var result = RefundStatistics.Calculate([]);

        result.Should().Be(new RefundStatistics(0, 0, 0, 0, 0, null));
    }

    [Fact]
    public void A_small_sample_does_not_assign_a_risk_score()
    {
        var purchases = Purchases(2);

        var result = new RefundRiskAssessment().Assess(Buyer, purchases,
            purchases.Select(item => Request(item.ItemId, Now.AddHours(-1))).ToList(), Now);

        result.Score.Should().BeNull();
        result.PaidItems.Should().Be(2);
    }

    [Fact]
    public void Approved_claims_do_not_raise_the_score()
    {
        var purchases = Purchases(5);
        var requests = purchases.Take(3).Select(item => Request(item.ItemId, Now.AddHours(-1), RefundStatus.Approved)).ToList();

        var result = new RefundRiskAssessment().Assess(Buyer, purchases, requests, Now);

        result.Score.Should().Be(0);
        result.Description.Should().Contain("sve reklamirane stavke");
    }

    [Fact]
    public void Rejection_alone_does_not_increase_risk_compared_with_a_pending_claim()
    {
        var purchases = Purchases(5);
        var requests = purchases.Take(3).Select(item => Request(item.ItemId, Now.AddHours(-1))).ToList();
        var pending = new RefundRiskAssessment().Assess(Buyer, purchases, requests, Now);

        var rejected = new RefundRiskAssessment().Assess(Buyer, purchases,
            requests.Select(request => request with { Status = RefundStatus.Rejected }).ToList(), Now);

        rejected.Score.Should().Be(pending.Score);
        rejected.Description.Should().Be(pending.Description);
    }

    [Fact]
    public void Complaints_by_other_buyers_on_the_same_content_reduce_the_contextual_contribution()
    {
        var purchases = Purchases(5);
        var requests = purchases.Take(3).Select(item => Request(item.ItemId, Now.AddHours(-1))).ToList();
        var withoutPeers = new RefundRiskAssessment().Assess(Buyer, purchases, requests, Now);
        requests.Add(Request(Guid.NewGuid(), Now.AddHours(-1)) with { BuyerId = Guid.NewGuid() });
        requests.Add(Request(Guid.NewGuid(), Now.AddHours(-1)) with { BuyerId = Guid.NewGuid() });

        var result = new RefundRiskAssessment().Assess(Buyer, purchases, requests, Now);

        result.Score.Should().BeLessThan(withoutPeers.Score!.Value);
        result.RequestedItems.Should().Be(3);
    }

    [Fact]
    public void Older_claims_have_less_influence_when_purchase_history_is_the_same()
    {
        var purchases = Purchases(5);
        var requests = purchases.Take(3).Select(item => Request(item.ItemId, Now.AddHours(-1))).ToList();
        var recent = new RefundRiskAssessment().Assess(Buyer, purchases, requests, Now);

        var older = new RefundRiskAssessment().Assess(Buyer, purchases,
            requests.Select(request => request with { SubmittedAt = Now.AddDays(-120) }).ToList(), Now);

        older.Score.Should().BeLessThan(recent.Score!.Value);
    }

    [Fact]
    public void Repeated_requests_do_not_inflate_the_number_of_refunded_items()
    {
        var purchases = Purchases(5);
        var requests = purchases.Take(3).Select(item => Request(item.ItemId, Now.AddHours(-2), RefundStatus.Rejected)).ToList();
        requests.Add(Request(purchases[0].ItemId, Now.AddHours(-1)));

        var result = new RefundRiskAssessment().Assess(Buyer, purchases, requests, Now);

        result.RequestedItems.Should().Be(3);
        result.Timeline.Sum(month => month.Requests).Should().Be(4);
    }

    [Fact]
    public void Incomplete_evidence_cannot_produce_a_high_risk_score()
    {
        var purchases = Purchases(10);
        var requests = purchases.Select(item => Request(item.ItemId, Now.AddHours(-1)) with
            { Reason = RefundReason.PersonalCircumstances }).ToList();
        requests.AddRange(requests.Select(request => request with { Id = Guid.NewGuid() }).ToList());

        var result = new RefundRiskAssessment().Assess(Buyer, purchases, requests, Now);

        result.Score.Should().BeLessThanOrEqualTo(59);
    }

    [Fact]
    public void Timeline_includes_the_partial_first_month_of_the_assessment_window()
    {
        var purchasedAt = Now.AddDays(-179);
        var item = new RefundPurchaseObservation(Guid.NewGuid(), purchasedAt);

        var result = new RefundRiskAssessment().Assess(Buyer, [item], [Request(item.ItemId, purchasedAt)], Now);

        result.Timeline.Sum(month => month.Requests).Should().Be(1);
        result.Timeline.Sum(month => month.PaidItems).Should().Be(1);
    }

    private static List<RefundPurchaseObservation> Purchases(int count) => Enumerable.Range(0, count)
        .Select(_ => new RefundPurchaseObservation(Guid.NewGuid(), Now.AddDays(-2))).ToList();

    private static RefundObservation Request(Guid itemId, DateTime at, RefundStatus status = RefundStatus.Pending) =>
        new(Guid.NewGuid(), Buyer, itemId, Entity, RefundReason.TechnicalProblem, status, 20, at, null);
}
