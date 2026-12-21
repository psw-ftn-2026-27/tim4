using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.MyNotifications;
using Shared.Api;
using Shared.Domain;

namespace Notifications.Api;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class MyNotificationsController : ControllerBase
{
    private readonly MyNotificationsService _service;
    private readonly MyNotificationsQueries _queries;

    public MyNotificationsController(MyNotificationsService service, MyNotificationsQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<NotificationDto>>> GetMine(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        await _queries.GetMineAsync(User.GetUserId(), page, pageSize);

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountDto>> GetUnreadCount() =>
        await _queries.GetUnreadCountAsync(User.GetUserId());

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult> MarkAsRead(Guid id)
    {
        await _service.MarkAsReadAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<ActionResult> MarkAllAsRead()
    {
        await _service.MarkAllAsReadAsync(User.GetUserId());
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(User.GetUserId(), id);
        return NoContent();
    }
}
