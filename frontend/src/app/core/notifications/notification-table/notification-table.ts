import { Component, input, output, signal } from '@angular/core';
import { formatDateTime } from '../../../shared/util/format';
import { NotificationDto, NotificationType } from '../my-notifications-dto';

export const TYPE_LABELS: Record<NotificationType, string> = {
  Payment: 'Uplata',
  Club: 'Klub',
  Announcement: 'Oglas',
  Challenge: 'Izazov',
};

// A rejected command shows in the row of its notification, next to the button that sent it.
export interface NotificationRowError {
  id: string;
  command: 'read' | 'delete';
  message: string;
}

// The user's notifications, one row each, the newest first. A notification with a link has its
// title as a link; one without has a plain title. An unread one shows "Nova" and can be marked as
// read; every one can be deleted after a confirmation next to its button.
@Component({
  selector: 'app-notification-table',
  styleUrl: './notification-table.scss',
  templateUrl: './notification-table.html',
})
export class NotificationTable {
  readonly notifications = input.required<NotificationDto[]>();
  readonly pending = input(false);
  readonly rowError = input<NotificationRowError | null>(null);

  readonly open = output<NotificationDto>();
  readonly markAsRead = output<string>();
  readonly delete = output<string>();

  protected readonly typeLabels = TYPE_LABELS;
  protected readonly formatDateTime = formatDateTime;

  // The notification whose deletion waits for the user's confirmation; one at a time.
  protected readonly deleting = signal<string | null>(null);

  // A click on the title of a notification with a link. An ordinary click is left to the page,
  // which marks the notification as read and then opens the link in this tab. A click that
  // opens a new tab (the middle button, or Ctrl, Cmd or Shift held) is left to the browser,
  // and the notification is only marked as read. Any other button (the right one) does nothing.
  protected follow(event: MouseEvent, notification: NotificationDto): void {
    if (event.button !== 0 && event.button !== 1) return;
    const newTab = event.button === 1 || event.ctrlKey || event.metaKey || event.shiftKey;
    if (newTab) {
      if (!notification.isRead) this.markAsRead.emit(notification.id);
      return;
    }
    event.preventDefault();
    this.open.emit(notification);
  }
}
