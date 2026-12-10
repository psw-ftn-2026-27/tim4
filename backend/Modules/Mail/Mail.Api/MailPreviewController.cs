using Mail.Application.MailPreview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mail.Api;

[ApiController]
[Route("api/mail/preview")]
[Authorize(Roles = "administrator")]
public sealed class MailPreviewController : ControllerBase
{
    private readonly MailPreviewService _previewService;

    public MailPreviewController(MailPreviewService previewService)
    {
        _previewService = previewService;
    }

    [HttpPost]
    public async Task<ActionResult> SendProbeMail(SendProbeMailDto dto)
    {
        await _previewService.SendProbeMailAsync(dto);
        return NoContent();
    }
}
