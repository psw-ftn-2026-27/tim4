using Notifications.Application.Notifications;
using Shared.Domain;

namespace Notifications.Application.MyNotifications;

// The user is always the one from the token, so a user only ever reads their own notifications.
public sealed class MyNotificationsQueries
{
    private readonly INotificationReadRepository _notificationReadRepository;

    public MyNotificationsQueries(INotificationReadRepository notificationReadRepository)
    {
        _notificationReadRepository = notificationReadRepository;
    }

    public async Task<UnreadCountDto> GetUnreadCountAsync(Guid userId)
    {
        return new UnreadCountDto(await _notificationReadRepository.CountUnreadAsync(userId));
    }

    public Task<PageResult<NotificationDto>> GetMineAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _notificationReadRepository.GetPageByRecipientAsync(userId, page, pageSize);
    }
}
