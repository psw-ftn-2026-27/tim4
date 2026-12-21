using FluentAssertions;
using Payment.Domain.Refunds;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class RefundRiskNarrativeTests
{
    private static RefundRiskPattern Baseline => new(20, 8, 8, 0, 0, 0, 0, false, 0, 0, false);

    [Fact]
    public void Frequent_personal_claims_are_described_together()
    {
        var pattern = Baseline with { PersonalItems = 5 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("veliki deo kupovina").And.Contain("lični razlozi");
    }

    [Fact]
    public void Repeated_claims_and_an_increasing_rate_are_both_visible()
    {
        var pattern = Baseline with { PaidItems = 40, RepeatedRequests = 2,
            ComparablePeriods = true, RecentRate = 0.8, PreviousRate = 0.2 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("ponavlja zahteve").And.Contain("porast učestalosti");
    }

    [Fact]
    public void A_third_material_factor_is_not_lost_when_two_others_are_combined()
    {
        var pattern = Baseline with { PersonalItems = 5, RepeatedRequests = 2,
            ComparablePeriods = true, RecentRate = 0.8, PreviousRate = 0.2 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("lični razlozi").And.Contain("dodatno porasla").And.Contain("ponovljeni zahtevi");
    }

    [Fact]
    public void Frequent_claims_keep_the_context_of_other_buyers_complaints()
    {
        var pattern = Baseline with { PeerSupportedItems = 4 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("veliki deo").And.Contain("drugi kupci").And.Contain("ublažava");
    }

    [Fact]
    public void Personal_repeated_and_growing_claims_do_not_duplicate_the_repeat_description()
    {
        var pattern = Baseline with { PaidItems = 40, PersonalItems = 5, RepeatedRequests = 2,
            ComparablePeriods = true, RecentRate = 0.8, PreviousRate = 0.2 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("lični razlozi").And.Contain("dodatno porasla")
            .And.NotContain("Postoje i ponovljeni");
    }

    [Fact]
    public void Mostly_approved_claims_are_a_mitigating_context()
    {
        var pattern = Baseline with { RequestedItems = 20, ApprovedItems = 12 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("Većina reklamiranih stavki ima odobren povraćaj");
    }

    [Fact]
    public void Entirely_approved_claims_do_not_produce_a_negative_pattern()
    {
        var pattern = Baseline with { UnapprovedItems = 0, ApprovedItems = 8 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("sve reklamirane stavke").And.NotContain("veliki deo");
    }

    [Fact]
    public void Older_patterns_are_not_presented_as_current_behavior()
    {
        var pattern = Baseline with { OnlyOlderClaims = true };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("stariji su od 30 dana").And.Contain("manju težinu");
    }

    [Fact]
    public void A_small_sample_does_not_generate_a_behavioral_accusation()
    {
        var pattern = Baseline with { PaidItems = 2, RequestedItems = 2, UnapprovedItems = 2, PersonalItems = 2 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("uzorak je premali").And.NotContain("preovlađuju");
    }

    [Fact]
    public void An_absent_history_has_a_clear_description()
    {
        var pattern = Baseline with { PaidItems = 0, RequestedItems = 0, UnapprovedItems = 0 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("nema zahteva");
    }

    [Fact]
    public void Growth_is_not_reported_without_comparable_periods()
    {
        var pattern = Baseline with { PaidItems = 40, ComparablePeriods = false, RecentRate = 1, PreviousRate = 0 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().NotContain("porasla").And.NotContain("porast");
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public void Personal_reasons_must_make_up_at_least_sixty_percent(int personal, bool dominant)
    {
        var pattern = Baseline with { PersonalItems = personal };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Contains("lični razlozi").Should().Be(dominant);
    }

    [Fact]
    public void A_twenty_percentage_point_rise_is_included_at_the_boundary()
    {
        var pattern = Baseline with { PaidItems = 40, ComparablePeriods = true, RecentRate = 0.6, PreviousRate = 0.4 };

        var description = new RefundRiskNarrative().Describe(pattern);

        description.Should().Contain("porasla");
    }
}
