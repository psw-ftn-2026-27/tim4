using Notifications.Application.Preferences;
using Notifications.Domain.Preferences;

namespace Notifications.Application.NotificationSettings;

// The user is always the one from the token, so a user only ever changes their own settings.
public sealed class NotificationSettingsService
{
    private readonly INotificationPreferencesRepository _preferencesRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationSettingsService(INotificationPreferencesRepository preferencesRepository, IUnitOfWork unitOfWork)
    {
        _preferencesRepository = preferencesRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task ChangeAsync(Guid userId, NotificationSettingsDto dto)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId);
        if (preferences is null)
        {
            preferences = new NotificationPreferences(userId);
            _preferencesRepository.Add(preferences);
        }

        preferences.ChangeTurnedOffTypes(dto.TurnedOffTypes);
        await _unitOfWork.SaveChangesAsync();
    }
}
