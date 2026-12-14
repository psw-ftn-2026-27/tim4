using Notifications.Application.NotificationSettings;

namespace Notifications.Application.Preferences;

public interface INotificationPreferencesReadRepository
{
    // Null when the user has never saved their settings.
    Task<NotificationSettingsDto?> GetByUserIdAsync(Guid userId);
}
