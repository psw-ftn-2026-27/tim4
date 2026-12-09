namespace Mail.Application.MailPreview;

public sealed record SendProbeMailDto(string Recipient, string TeamName, DateTime GatheringAt);
