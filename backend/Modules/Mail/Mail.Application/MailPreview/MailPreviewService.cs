using System.Globalization;
using Mail.Contracts;

namespace Mail.Application.MailPreview;

// The preview page asks for a team-gathering notice through IMailSender, the same way any module does.
public sealed class MailPreviewService
{
    private const string GatheringSubject = "Okupljanje ekipe {nazivEkipe}";
    private const string GatheringBody =
        "Zdravo,\n\nekipa {nazivEkipe} se okuplja {vremeOkupljanja} (UTC).\n\nVidimo se!";

    private readonly IMailSender _mailSender;

    public MailPreviewService(IMailSender mailSender)
    {
        _mailSender = mailSender;
    }

    public Task SendProbeMailAsync(SendProbeMailDto dto)
    {
        var data = new Dictionary<string, string>
        {
            ["nazivEkipe"] = dto.TeamName,
            ["vremeOkupljanja"] = dto.GatheringAt.ToString("dd.MM.yyyy. 'u' HH:mm", CultureInfo.InvariantCulture)
        };
        return _mailSender.RequestMailAsync(dto.Recipient, GatheringSubject, GatheringBody, data);
    }
}
