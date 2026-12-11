using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;
using Shared.Domain.Exceptions;

namespace Notifications.Application.MyNotifications;

// The user is always the one from the token. Another user's notification is refused as if it
// did not exist.
public sealed class MyNotificationsService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MyNotificationsService(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task MarkAsReadAsync(Guid userId, Guid notificationId)
    {
        var notification = await GetOwnAsync(userId, notificationId);

        notification.MarkAsRead();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync(Guid userId)
    {
        var unread = await _notificationRepository.GetUnreadByRecipientAsync(userId);

        foreach (var notification in unread)
        {
            notification.MarkAsRead();
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid userId, Guid notificationId)
    {
        var notification = await GetOwnAsync(userId, notificationId);

        _notificationRepository.Remove(notification);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Notification> GetOwnAsync(Guid userId, Guid notificationId)
    {
        var notification = await _notificationRepository.GetAsync(notificationId);
        if (notification is null || notification.RecipientId != userId)
        {
            throw new NotFoundException("Notifikacija nije pronađena.");
        }
        return notification;
    }
}
