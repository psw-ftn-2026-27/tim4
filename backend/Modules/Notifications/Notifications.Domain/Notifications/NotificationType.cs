namespace Notifications.Domain.Notifications;

// The closed list of notification types. The platform keeps it in step with the list in
// Notifications.Contracts; a new type is added in both, on a team's request.
public enum NotificationType
{
    Payment,
    Club,
    Announcement,
    Challenge
}
