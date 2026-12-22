using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Api;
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

    [Fact]
    public async Task Module_sends_a_notification_of_a_type_the_recipient_turned_off_and_it_is_not_stored()
    {
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var notificationCountBefore = arrangeContext.Notifications.Count();

        await notificationsApi.SendAsync(WellKnownUsers.Explorer, NotificationType.Club, "Poziv u klub",
            "Pozvani ste da se pridružite klubu planinara.", "/social/clubs/planinari");

        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count().Should().Be(notificationCountBefore);
    }

    [Fact]
    public async Task Sent_notification_is_signalled_live_on_every_open_connection_of_the_recipient_only()
    {
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        await using var recipientFirstConnection = CreateHubConnection(Factory.CreateAccessToken(WellKnownUsers.SecondExplorer, "explorer"));
        await using var recipientSecondConnection = CreateHubConnection(Factory.CreateAccessToken(WellKnownUsers.SecondExplorer, "explorer"));
        await using var otherUserConnection = CreateHubConnection(Factory.CreateAccessToken(WellKnownUsers.Explorer, "explorer"));
        var recipientFirstSignal = ListenForNewNotification(recipientFirstConnection);
        var recipientSecondSignal = ListenForNewNotification(recipientSecondConnection);
        var otherUserSignal = ListenForNewNotification(otherUserConnection);
        await recipientFirstConnection.StartAsync();
        await recipientSecondConnection.StartAsync();
        await otherUserConnection.StartAsync();

        await notificationsApi.SendAsync(WellKnownUsers.SecondExplorer, NotificationType.Club, "Poziv u klub",
            "Pozvani ste da se pridružite klubu planinara.", "/social/clubs/planinari");

        await FluentActions.Awaiting(() => recipientFirstSignal).Should().CompleteWithinAsync(TimeSpan.FromSeconds(5));
        await FluentActions.Awaiting(() => recipientSecondSignal).Should().CompleteWithinAsync(TimeSpan.FromSeconds(5));
        otherUserSignal.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Live_connection_without_a_token_is_refused()
    {
        await using var connection = CreateHubConnection(null);

        var connect = () => connection.StartAsync();

        (await connect.Should().ThrowAsync<HttpRequestException>())
            .Which.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // Connects over WebSockets to the in-memory test server, with the token in the query string
    // the way a browser sends it.
    private HubConnection CreateHubConnection(string? accessToken)
    {
        var path = accessToken is null ? NotificationsHub.Path : $"{NotificationsHub.Path}?access_token={accessToken}";
        var server = Factory.Server;

        return new HubConnectionBuilder()
            .WithUrl(new Uri(server.BaseAddress, path), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
                options.WebSocketFactory = (context, _) =>
                    new ValueTask<System.Net.WebSockets.WebSocket>(
                        server.CreateWebSocketClient().ConnectAsync(context.Uri, CancellationToken.None));
            })
            .Build();
    }

    private static Task ListenForNewNotification(HubConnection connection)
    {
        var signal = new TaskCompletionSource();
        connection.On(NotificationsHub.NewNotificationMethod, () => signal.TrySetResult());
        return signal.Task;
    }
}
