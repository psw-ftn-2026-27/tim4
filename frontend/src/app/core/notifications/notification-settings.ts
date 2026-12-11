import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { NotificationSettingsDto } from './notification-settings-dto';

// The command of the notification settings page: save the whole set of turned-off types at once.
// It changes neither the list nor the bell, because notifications that already arrived stay (P3).
// The page reads the settings itself, with an httpResource of /api/notifications/settings.
@Injectable({ providedIn: 'root' })
export class NotificationSettings {
  private readonly http = inject(HttpClient);

  async change(dto: NotificationSettingsDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/notifications/settings', dto));
  }
}
