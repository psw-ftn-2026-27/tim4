import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { PageResult } from '../../../shared/api/page-result';
import { serverMessage } from '../../../shared/util/server-message';
import { LiveNotifications } from '../live-notifications';
import { MyNotificationsService } from '../my-notifications';
import { NotificationDto } from '../my-notifications-dto';
import { NotificationRowError, NotificationTable } from '../notification-table/notification-table';

const PAGE_SIZE = 20;

// The signed-in user's notifications from every module, the newest first, one page at a time.
// Opening the page or another page of the list marks nothing as read; only the commands do.
@Component({
  imports: [NotificationTable, RouterLink],
  selector: 'app-notification-list',
  styleUrl: './notification-list.scss',
  templateUrl: './notification-list.html',
})
export class NotificationList {
  private readonly commands = inject(MyNotificationsService);
  private readonly router = inject(Router);
  private readonly liveNotifications = inject(LiveNotifications);

  protected readonly page = signal(1);

  protected readonly notifications = httpResource<PageResult<NotificationDto>>(
    () => `/api/notifications?page=${this.page()}&pageSize=${PAGE_SIZE}`,
  );

  // The value of LiveNotifications.changed this page has already answered.
  private seenLiveVersion = this.liveNotifications.changed();

  constructor() {
    // An effect, because the live connection (a signal) must make the list read again with
    // reload(), which keeps the rows on screen while the new page loads, so an open delete
    // confirmation stays open. Only the first page is read again, so the new one shows on top;
    // a later page stays as it is, so its rows do not move while the user reads them.
    // reload() does nothing while a first read is still loading, so the signal counts as
    // answered only once reload() starts; reading isLoading() runs the effect again when that
    // read ends.
    effect(() => {
      const version = this.liveNotifications.changed();
      this.notifications.isLoading();
      if (version === this.seenLiveVersion) return;
      if (this.page() !== 1 || this.notifications.reload()) this.seenLiveVersion = version;
    });
  }

  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil((this.notifications.value()?.totalCount ?? 0) / PAGE_SIZE)),
  );

  protected readonly pending = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly rowError = signal<NotificationRowError | null>(null);
  // "Označi sve kao pročitane" is the header's button, so its failure shows under the header.
  protected readonly pageError = signal<string | null>(null);

  protected changePage(change: number): void {
    const page = this.page() + change;
    if (page >= 1 && page <= this.pageCount()) {
      this.page.set(page);
      this.rowError.set(null);
    }
  }

  // A click on the title of a notification with a link: mark it as read, wait for the answer,
  // then open the link whatever the answer was. A failure shows nothing; the notification stays
  // unread (P6).
  protected async open(notification: NotificationDto): Promise<void> {
    if (notification.link === null) return;
    if (!notification.isRead) {
      try {
        await this.commands.markAsRead(notification.id);
      } catch {
        // The user still reaches the page; the notification stays unread.
      }
    }
    await this.router.navigateByUrl(notification.link);
  }

  protected async markAsRead(id: string): Promise<void> {
    if (this.pending()) return;
    this.start();
    try {
      await this.commands.markAsRead(id);
      this.notice.set('Notifikacija je označena kao pročitana.');
      this.notifications.reload();
    } catch (failure) {
      this.rowError.set({
        id,
        command: 'read',
        message: serverMessage(failure, 'Notifikacija nije označena kao pročitana.'),
      });
    } finally {
      this.pending.set(false);
    }
  }

  protected async markAllAsRead(): Promise<void> {
    if (this.pending()) return;
    this.start();
    try {
      await this.commands.markAllAsRead();
      this.notice.set('Sve notifikacije su označene kao pročitane.');
      this.notifications.reload();
    } catch (failure) {
      this.pageError.set(serverMessage(failure, 'Notifikacije nisu označene kao pročitane.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async delete(id: string): Promise<void> {
    if (this.pending()) return;
    this.start();
    try {
      await this.commands.delete(id);
      this.notice.set('Notifikacija je obrisana.');
      // The last notification of the last page: go back one page instead of showing it empty.
      const onPage = this.notifications.value()?.items.length ?? 0;
      if (onPage === 1 && this.page() > 1) {
        this.page.update((page) => page - 1);
      } else {
        this.notifications.reload();
      }
    } catch (failure) {
      this.rowError.set({
        id,
        command: 'delete',
        message: serverMessage(failure, 'Notifikacija nije obrisana.'),
      });
    } finally {
      this.pending.set(false);
    }
  }

  private start(): void {
    this.pending.set(true);
    this.notice.set(null);
    this.rowError.set(null);
    this.pageError.set(null);
  }
}
