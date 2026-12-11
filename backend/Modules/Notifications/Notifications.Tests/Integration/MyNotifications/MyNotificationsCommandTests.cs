using System.Net;
using FluentAssertions;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.MyNotifications;

public sealed class MyNotificationsCommandTests : BaseIntegrationTest
{
    public MyNotificationsCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_marks_own_notification_as_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notification = NotificationSeed.ExplorerUnreadClubInvitation;

        var response = await client.PostAsync($"/api/notifications/{notification.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(stored => stored.Id == notification.Id).IsRead.Should().BeTrue();
    }

    [Fact]
    public async Task Marking_another_users_notification_is_refused_as_if_it_did_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var notification = NotificationSeed.ExplorerUnreadClubInvitation;

        var response = await client.PostAsync($"/api/notifications/{notification.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(stored => stored.Id == notification.Id).IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_a_notification_as_read()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/notifications/{NotificationSeed.ExplorerUnreadClubInvitation.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Marking_all_as_read_marks_every_unread_notification_of_the_user_and_no_one_elses()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync("/api/notifications/read-all", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Where(stored => stored.RecipientId == WellKnownUsers.Explorer)
            .Should().OnlyContain(stored => stored.IsRead);
        assertContext.Notifications.Single(stored => stored.Id == NotificationSeed.SecondExplorerUnreadChallenge.Id)
            .IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_all_notifications_as_read()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/notifications/read-all", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task User_deletes_own_notification_for_good()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notification = NotificationSeed.ExplorerUnreadPayment;
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var notificationCountBefore = arrangeContext.Notifications.Count();

        var response = await client.DeleteAsync($"/api/notifications/{notification.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count().Should().Be(notificationCountBefore - 1);
        assertContext.Notifications.Any(stored => stored.Id == notification.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Deleting_another_users_notification_is_refused_as_if_it_did_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var notification = NotificationSeed.ExplorerUnreadPayment;
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var notificationCountBefore = arrangeContext.Notifications.Count();

        var response = await client.DeleteAsync($"/api/notifications/{notification.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count().Should().Be(notificationCountBefore);
        assertContext.Notifications.Any(stored => stored.Id == notification.Id).Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_notification()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/notifications/{NotificationSeed.ExplorerUnreadPayment.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
