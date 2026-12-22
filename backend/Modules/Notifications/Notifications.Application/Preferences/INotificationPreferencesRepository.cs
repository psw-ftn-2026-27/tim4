using Notifications.Domain.Preferences;

namespace Notifications.Application.Preferences;

public interface INotificationPreferencesRepository
{
    Task<NotificationPreferences?> GetByUserIdAsync(Guid userId);
    void Add(NotificationPreferences preferences);
}
