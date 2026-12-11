using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationSettings;

public sealed record NotificationSettingsDto(List<NotificationType> TurnedOffTypes);
