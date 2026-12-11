// Mirrors Notifications.Application.NotificationSettings on the server, one to one.

import { NotificationType } from './my-notifications-dto';

export interface NotificationSettingsDto {
  turnedOffTypes: NotificationType[];
}
