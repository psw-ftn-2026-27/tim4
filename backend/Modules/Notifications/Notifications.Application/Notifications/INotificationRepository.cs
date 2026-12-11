using Notifications.Domain.Notifications;

namespace Notifications.Application.Notifications;

public interface INotificationRepository
{
    Task<Notification?> GetAsync(Guid id);
    Task<List<Notification>> GetUnreadByRecipientAsync(Guid recipientId);
    void Add(Notification notification);
    void Remove(Notification notification);
}
