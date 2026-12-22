namespace Notifications.Contracts;

// How a module sends a notification to one user. The module calls it only after its own save,
// because the notification is stored in the Notifications module's own transaction.
// link is an optional path inside the application that starts with / (for example
// /exploration/tours/{id}); an empty title or text, or an outside address, is a programmer
// error and is refused with a DomainException.
public interface INotificationsApi
{
    Task SendAsync(Guid recipientId, NotificationType type, string title, string text, string? link);
}
