using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Notifications.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSending;

public sealed class NotificationSendingContractCommandTests : BaseIntegrationTest
{
    public NotificationSendingContractCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Module_sends_a_notification_and_it_is_stored_unread_for_the_recipient()
    {
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var notificationCountBefore = arrangeContext.Notifications.Count();

        await notificationsApi.SendAsync(WellKnownUsers.SecondExplorer, NotificationType.Club, "Poziv u klub",
            "Pozvani ste da se pridružite klubu planinara.", "/social/clubs/planinari");

        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count().Should().Be(notificationCountBefore + 1);
        var stored = assertContext.Notifications.Single(notification =>
            notification.RecipientId == WellKnownUsers.SecondExplorer && notification.Title == "Poziv u klub");
        stored.Type.Should().Be(Domain.Notifications.NotificationType.Club);
        stored.Text.Should().Be("Pozvani ste da se pridružite klubu planinara.");
        stored.Link!.Value.Should().Be("/social/clubs/planinari");
        stored.IsRead.Should().BeFalse();
    }
}
