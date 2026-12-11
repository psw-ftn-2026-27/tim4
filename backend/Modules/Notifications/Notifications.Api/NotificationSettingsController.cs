using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.NotificationSettings;
using Shared.Api;

namespace Notifications.Api;

// Every signed-in user, of any role, reads and changes only their own settings.
[ApiController]
[Route("api/notifications/settings")]
[Authorize]
public sealed class NotificationSettingsController : ControllerBase
{
    private readonly NotificationSettingsService _service;
    private readonly NotificationSettingsQueries _queries;

    public NotificationSettingsController(NotificationSettingsService service, NotificationSettingsQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<NotificationSettingsDto>> Get() =>
        await _queries.GetAsync(User.GetUserId());

    [HttpPut]
    public async Task<ActionResult> Change(NotificationSettingsDto dto)
    {
        await _service.ChangeAsync(User.GetUserId(), dto);
        return NoContent();
    }
}
