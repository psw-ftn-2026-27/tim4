using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Application.MyNotifications;
using Notifications.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.MyNotifications;

public sealed class MyNotificationsQueryTests : BaseIntegrationTest
{
    public MyNotificationsQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_sees_only_own_notifications_newest_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = NotificationSeed.All.Where(notification => notification.RecipientId == WellKnownUsers.Explorer)
            .ToList();

        var mine = await client.GetFromJsonAsync<PageResult<NotificationDto>>(
            "/api/notifications?pageSize=100", JsonOptions);

        mine!.TotalCount.Should().Be(expected.Count);
        mine.Items.Select(notification => notification.Id)
            .Should().BeEquivalentTo(expected.Select(notification => notification.Id));
        mine.Items.Select(notification => notification.CreatedAt).Should().BeInDescendingOrder();
        mine.Items.Single(notification => notification.Id == NotificationSeed.ExplorerUnreadClubInvitation.Id).Link
            .Should().Be("/social");
        mine.Items.Single(notification => notification.Id == NotificationSeed.ExplorerUnreadWithoutLink.Id).Link
            .Should().BeNull();
        mine.Items.Single(notification => notification.Id == NotificationSeed.ExplorerReadAnnouncement.Id).IsRead
            .Should().BeTrue();
    }

    [Fact]
    public async Task Second_page_holds_the_next_notifications_and_the_count_covers_all_of_them()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = NotificationSeed.All.Where(notification => notification.RecipientId == WellKnownUsers.Explorer)
            .OrderByDescending(notification => notification.CreatedAt.Ticks / TimeSpan.TicksPerMicrosecond)
            .ThenBy(notification => notification.Id)
            .ToList();

        var secondPage = await client.GetFromJsonAsync<PageResult<NotificationDto>>(
            "/api/notifications?page=2&pageSize=2", JsonOptions);

        secondPage!.TotalCount.Should().Be(expected.Count);
        secondPage.Items.Select(notification => notification.Id)
            .Should().Equal(expected.Skip(2).Take(2).Select(notification => notification.Id));
    }

    [Fact]
    public async Task Bell_counts_only_the_users_unread_notifications()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = NotificationSeed.All.Count(notification =>
            notification.RecipientId == WellKnownUsers.Explorer && !notification.IsRead);

        var unread = await client.GetFromJsonAsync<UnreadCountDto>("/api/notifications/unread-count", JsonOptions);

        unread!.Count.Should().Be(expected);
    }
}
