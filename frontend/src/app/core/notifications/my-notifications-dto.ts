// Mirrors Notifications.Application.MyNotifications on the server, one to one.

export type NotificationType = 'Payment' | 'Club' | 'Announcement' | 'Challenge';

export interface NotificationDto {
  id: string;
  type: NotificationType;
  title: string;
  text: string;
  link: string | null;
  createdAt: string;
  isRead: boolean;
}

export interface UnreadCountDto {
  count: number;
}
