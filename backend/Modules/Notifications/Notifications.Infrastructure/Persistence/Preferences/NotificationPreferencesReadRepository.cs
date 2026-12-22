using Microsoft.EntityFrameworkCore;
using Notifications.Application.NotificationSettings;
using Notifications.Application.Preferences;

namespace Notifications.Infrastructure.Persistence.Preferences;

internal sealed class NotificationPreferencesReadRepository : INotificationPreferencesReadRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationPreferencesReadRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<NotificationSettingsDto?> GetByUserIdAsync(Guid userId)
    {
        return _dbContext.NotificationPreferences
            .Where(preferences => preferences.UserId == userId)
            .Select(preferences => new NotificationSettingsDto(preferences.TurnedOffTypes))
            .FirstOrDefaultAsync();
    }
}
