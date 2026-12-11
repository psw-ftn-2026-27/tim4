import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BarRefresh } from '../../shared/bar/bar-refresh';

// The commands of the notifications page: mark one or all as read, delete one. Each changes the
// unread count on the bell, so it tells the bar to read it again right after the await.
// The page reads the notifications itself, with an httpResource of /api/notifications.
@Injectable({ providedIn: 'root' })
export class MyNotificationsService {
  private readonly http = inject(HttpClient);
  private readonly barRefresh = inject(BarRefresh);

  async markAsRead(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/notifications/${id}/read`, null));
    this.barRefresh.refresh();
  }

  async markAllAsRead(): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/notifications/read-all', null));
    this.barRefresh.refresh();
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`/api/notifications/${id}`));
    this.barRefresh.refresh();
  }
}
