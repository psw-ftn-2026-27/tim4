using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Notifications.Application.NotificationSending;

namespace Notifications.Api;

// Lives next to the hub because only Api may name ASP.NET types such as IHubContext.
// A failed live delivery is logged and swallowed: the notification is already saved, the sender
// must not see an error, and the recipient sees it on the next read.
internal sealed class HubLiveNotifications : ILiveNotifications
{
    private readonly IHubContext<NotificationsHub> _hubContext;
    private readonly ILogger<HubLiveNotifications> _logger;

    public HubLiveNotifications(IHubContext<NotificationsHub> hubContext, ILogger<HubLiveNotifications> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task SignalNewNotificationAsync(Guid recipientId)
    {
        try
        {
            await _hubContext.Clients.User(recipientId.ToString()).SendAsync(NotificationsHub.NewNotificationMethod);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Live delivery of a new notification to user {RecipientId} failed.", recipientId);
        }
    }
}
