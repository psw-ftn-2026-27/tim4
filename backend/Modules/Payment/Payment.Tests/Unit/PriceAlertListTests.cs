using FluentAssertions;
using Payment.Domain.PriceAlertLists;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class PriceAlertListTests
{
    private static readonly DateTime Now = new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_buyer_with_ten_active_alerts_cannot_set_an_eleventh()
    {
        var list = ListWithTenAlerts();

        var set = () => list.SetAlert(Guid.NewGuid(), 50, 100, Now);

        set.Should().Throw<DomainException>();
        list.Alerts.Should().HaveCount(10);
    }

    [Fact]
    public void An_alert_that_was_triggered_frees_its_place_for_a_new_one()
    {
        var list = ListWithTenAlerts();
        list.DeactivateForPriceDrop(list.Alerts[0].ProductId, 40);

        var alert = list.SetAlert(Guid.NewGuid(), 50, 100, Now);

        alert.Status.Should().Be(PriceAlertStatus.Active);
        list.Alerts.Count(alert => alert.IsActive).Should().Be(10);
    }

    [Fact]
    public void A_buyer_cannot_have_two_active_alerts_for_the_same_product()
    {
        var list = new PriceAlertList(Guid.NewGuid());
        var productId = Guid.NewGuid();
        list.SetAlert(productId, 50, 100, Now);

        var set = () => list.SetAlert(productId, 60, 100, Now);

        set.Should().Throw<DomainException>();
        list.Alerts.Should().ContainSingle();
    }

    [Fact]
    public void An_alert_triggered_by_a_price_drop_awaits_its_notification_until_it_is_marked_as_sent()
    {
        var list = new PriceAlertList(Guid.NewGuid());
        var alert = list.SetAlert(Guid.NewGuid(), 50, 100, Now);
        list.DeactivateForPriceDrop(alert.ProductId, 40);
        list.AlertsAwaitingNotification.Should().ContainSingle();

        list.MarkNotified(alert.Id, Now);

        list.AlertsAwaitingNotification.Should().BeEmpty();
        alert.NotifiedAt.Should().Be(Now);
    }

    [Fact]
    public void An_active_alert_cannot_be_marked_as_notified()
    {
        var list = new PriceAlertList(Guid.NewGuid());
        var alert = list.SetAlert(Guid.NewGuid(), 50, 100, Now);

        var mark = () => list.MarkNotified(alert.Id, Now);

        mark.Should().Throw<DomainException>();
        alert.NotifiedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(100L)]
    [InlineData(101L)]
    public void A_target_price_that_is_not_above_zero_and_below_the_current_price_is_rejected(long targetPrice)
    {
        var list = new PriceAlertList(Guid.NewGuid());

        var set = () => list.SetAlert(Guid.NewGuid(), targetPrice, 100, Now);

        set.Should().Throw<DomainException>();
        list.Alerts.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(100L)]
    public void A_changed_target_price_that_is_not_above_zero_and_below_the_current_price_is_rejected(long targetPrice)
    {
        var list = new PriceAlertList(Guid.NewGuid());
        var alert = list.SetAlert(Guid.NewGuid(), 50, 100, Now);

        var change = () => list.ChangeTargetPrice(alert.Id, targetPrice, 100);

        change.Should().Throw<DomainException>();
        alert.TargetPrice.Should().Be(50);
    }

    [Theory]
    [InlineData(80L, true)]
    [InlineData(70L, false)]
    public void A_price_drop_triggers_an_alert_only_when_the_new_price_is_strictly_below_its_target(long targetPrice,
        bool triggers)
    {
        var list = new PriceAlertList(Guid.NewGuid());
        var alert = list.SetAlert(Guid.NewGuid(), targetPrice, 100, Now);
        var otherProductAlert = list.SetAlert(Guid.NewGuid(), 90, 100, Now);

        var triggered = list.DeactivateForPriceDrop(alert.ProductId, 70);

        triggered.Should().Be(triggers);
        alert.IsActive.Should().Be(!triggers);
        otherProductAlert.IsActive.Should().BeTrue();
    }

    private static PriceAlertList ListWithTenAlerts()
    {
        var list = new PriceAlertList(Guid.NewGuid());
        for (var index = 0; index < PriceAlertList.MaxActiveAlerts; index++)
        {
            list.SetAlert(Guid.NewGuid(), 50, 100, Now);
        }
        return list;
    }
}
