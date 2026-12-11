using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Notifications.Api;

// The live connection of a signed-in user. Like a controller it is an entry point, but it holds no
// state and reads nothing: the server only pushes the signal, and the client then calls the queries.
// SignalR identifies the connection's user by the same claim User.GetUserId() reads, so
// Clients.User(id) reaches every open connection of that user and nobody else.
[Authorize]
public sealed class NotificationsHub : Hub
{
    public const string Path = "/api/notifications/hub";
    public const string NewNotificationMethod = "NewNotification";
}
