import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { NotificationType } from '../my-notifications-dto';
import { NotificationSettings } from '../notification-settings';
import { NotificationSettingsDto } from '../notification-settings-dto';

export const SETTINGS_TYPE_LABELS: Record<NotificationType, string> = {
  Payment: 'Uplate',
  Club: 'Klubovi',
  Announcement: 'Obaveštenja',
  Challenge: 'Izazovi',
};

// One checkbox per type; checked means the type is turned on.
const ALL_ON: Record<NotificationType, boolean> = {
  Payment: true,
  Club: true,
  Announcement: true,
  Challenge: true,
};

// The signed-in user's notification settings: which types they receive. The page first shows the
// saved settings; "Izmeni" fills the form from them, and "Sačuvaj" sends the whole set at once.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-notification-settings',
  styleUrl: './settings.scss',
  templateUrl: './settings.html',
})
export class Settings {
  private readonly notificationSettings = inject(NotificationSettings);

  // A user who has never saved their settings gets an empty set, so every type is on.
  protected readonly settings = httpResource<NotificationSettingsDto>(
    () => '/api/notifications/settings',
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly editing = signal(false);

  protected readonly form = form(signal({ ...ALL_ON }));

  protected readonly typeLabels = SETTINGS_TYPE_LABELS;

  protected readonly summary = computed(() => {
    if (!this.settings.hasValue()) {
      return null;
    }
    const turnedOff = this.settings.value().turnedOffTypes;
    return turnedOff.length === 0
      ? 'Svi tipovi su uključeni.'
      : `Isključeno: ${turnedOff.map((type) => this.typeLabels[type]).join(', ')}.`;
  });

  protected startEdit(settings: NotificationSettingsDto): void {
    this.error.set(null);
    this.notice.set(null);
    this.form().reset({
      Payment: !settings.turnedOffTypes.includes('Payment'),
      Club: !settings.turnedOffTypes.includes('Club'),
      Announcement: !settings.turnedOffTypes.includes('Announcement'),
      Challenge: !settings.turnedOffTypes.includes('Challenge'),
    });
    this.editing.set(true);
  }

  protected cancelEdit(): void {
    this.error.set(null);
    this.editing.set(false);
  }

  // Every type may be turned off; the form has no rule that one must stay on.
  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await this.notificationSettings.change(this.toDto());
      this.notice.set('Podešavanja su sačuvana.');
      this.editing.set(false);
      this.settings.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Podešavanja nisu sačuvana. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }

  // The server keeps the turned-off types, so the unchecked boxes are sent.
  private toDto(): NotificationSettingsDto {
    const turnedOffTypes: NotificationType[] = [];
    if (!this.form.Payment().value()) {
      turnedOffTypes.push('Payment');
    }
    if (!this.form.Club().value()) {
      turnedOffTypes.push('Club');
    }
    if (!this.form.Announcement().value()) {
      turnedOffTypes.push('Announcement');
    }
    if (!this.form.Challenge().value()) {
      turnedOffTypes.push('Challenge');
    }
    return { turnedOffTypes };
  }
}
