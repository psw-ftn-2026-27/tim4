using Notifications.Application.Preferences;

namespace Notifications.Application.NotificationSettings;

// The user is always the one from the token, so a user only ever reads their own settings.
public sealed class NotificationSettingsQueries
{
    private readonly INotificationPreferencesReadRepository _preferencesReadRepository;

    public NotificationSettingsQueries(INotificationPreferencesReadRepository preferencesReadRepository)
    {
        _preferencesReadRepository = preferencesReadRepository;
    }

    // A user who has never saved their settings has nothing turned off.
    public async Task<NotificationSettingsDto> GetAsync(Guid userId)
    {
        return await _preferencesReadRepository.GetByUserIdAsync(userId) ?? new NotificationSettingsDto([]);
    }
}
