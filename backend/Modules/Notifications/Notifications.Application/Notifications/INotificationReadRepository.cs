using Notifications.Application.MyNotifications;
using Shared.Domain;

namespace Notifications.Application.Notifications;

public interface INotificationReadRepository
{
    Task<int> CountUnreadAsync(Guid recipientId);
    // One page of the recipient's notifications, newest first.
    Task<PageResult<NotificationDto>> GetPageByRecipientAsync(Guid recipientId, int page, int pageSize);
}
