namespace Notifications.Application.NotificationSending;

// Tells a recipient's open connections that a new notification arrived. Declared here because
// Application must not name ASP.NET types; the adapter in Notifications.Api implements it.
public interface ILiveNotifications
{
    Task SignalNewNotificationAsync(Guid recipientId);
}
