using Notifications.Application.Notifications;
using Notifications.Contracts;
using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationSending;

// The contract other modules use to send a notification. The recipient is given by the caller.
public sealed class NotificationSendingService : INotificationsApi
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationSendingService(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task SendAsync(Guid recipientId, Contracts.NotificationType type, string title, string text, string? link)
    {
        var notification = new Notification(recipientId, ToDomain(type), title, text,
            link is null ? null : new NotificationLink(link));

        _notificationRepository.Add(notification);
        await _unitOfWork.SaveChangesAsync();
    }

    // Domain must not reference Contracts, so the contract's type is translated here.
    private static Domain.Notifications.NotificationType ToDomain(Contracts.NotificationType type) => type switch
    {
        Contracts.NotificationType.Payment => Domain.Notifications.NotificationType.Payment,
        Contracts.NotificationType.Club => Domain.Notifications.NotificationType.Club,
        Contracts.NotificationType.Announcement => Domain.Notifications.NotificationType.Announcement,
        Contracts.NotificationType.Challenge => Domain.Notifications.NotificationType.Challenge,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
