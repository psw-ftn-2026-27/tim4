using Microsoft.EntityFrameworkCore;
using Notifications.Application.Preferences;
using Notifications.Domain.Preferences;

namespace Notifications.Infrastructure.Persistence.Preferences;

internal sealed class NotificationPreferencesRepository : INotificationPreferencesRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationPreferencesRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<NotificationPreferences?> GetByUserIdAsync(Guid userId)
    {
        return _dbContext.NotificationPreferences.FirstOrDefaultAsync(preferences => preferences.UserId == userId);
    }

    public void Add(NotificationPreferences preferences)
    {
        _dbContext.NotificationPreferences.Add(preferences);
    }
}
