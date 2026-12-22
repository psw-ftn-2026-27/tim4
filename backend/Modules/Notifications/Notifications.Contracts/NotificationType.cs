namespace Notifications.Contracts;

// The closed list of notification types, kept by the platform. A module sends a new event as
// an existing type whenever it fits; a new type is added only by the platform, on request.
public enum NotificationType
{
    Payment,
    Club,
    Announcement,
    Challenge
}
