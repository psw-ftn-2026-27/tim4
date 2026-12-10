using Microsoft.EntityFrameworkCore;
using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal sealed class NotificationRepository : INotificationRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Notification?> GetAsync(Guid id)
    {
        return _dbContext.Notifications.FirstOrDefaultAsync(notification => notification.Id == id);
    }

    public Task<List<Notification>> GetUnreadByRecipientAsync(Guid recipientId)
    {
        return _dbContext.Notifications
            .Where(notification => notification.RecipientId == recipientId && !notification.IsRead)
            .ToListAsync();
    }

    public void Add(Notification notification)
    {
        _dbContext.Notifications.Add(notification);
    }

    public void Remove(Notification notification)
    {
        _dbContext.Notifications.Remove(notification);
    }
}
