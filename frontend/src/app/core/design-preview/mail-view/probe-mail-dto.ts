// Mirrors Mail.Application.MailPreview on the server, one to one.

export interface SendProbeMailDto {
  recipient: string;
  teamName: string;
  gatheringAt: string;
}
