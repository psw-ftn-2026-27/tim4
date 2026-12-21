using Notifications.Domain.Notifications;

namespace Notifications.Application.MyNotifications;

public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Text,
    string? Link,
    DateTime CreatedAt,
    bool IsRead);
