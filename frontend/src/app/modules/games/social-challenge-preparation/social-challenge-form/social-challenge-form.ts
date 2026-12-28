import { Component, OnInit, input, output, signal } from '@angular/core';
import { FormField, form, max, maxLength, min, required, validate } from '@angular/forms/signals';
import { LocationMap, MapCoordinates } from '../../../../shared/map/location-map';
import { SocialChallengeDetailsDto } from '../../api/games-api-types';

@Component({
  imports: [FormField, LocationMap],
  selector: 'app-social-challenge-form',
  templateUrl: './social-challenge-form.html',
  styleUrl: './social-challenge-form.scss',
})
export class SocialChallengeForm implements OnInit {
  readonly initial = input<SocialChallengeDetailsDto>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly save = output<SocialChallengeDetailsDto>();

  private readonly model = signal({
    name: '',
    start: '',
    end: '',
    requiredParticipants: null as number | null,
    rangeInMeters: null as number | null,
    xpReward: null as number | null,
    completionMessage: '',
    location: null as MapCoordinates | null,
  });

  protected readonly fields = form(this.model, (path) => {
    validate(path.name, ({ value }) =>
      value().trim() ? null : { kind: 'required', message: 'Naziv izazova je obavezan.' },
    );
    required(path.start);
    required(path.end);
    validate(path.end, ({ value, valueOf }) => {
      const start = valueOf(path.start);
      const end = value();
      if (!start || !end) return null;
      return this.withSeconds(start) >= this.withSeconds(end)
        ? { kind: 'interval', message: 'Vreme završetka mora biti posle vremena početka istog dana.' }
        : null;
    });
    required(path.requiredParticipants);
    required(path.rangeInMeters);
    required(path.xpReward);
    validate(path.completionMessage, ({ value }) =>
      value().trim() ? null : { kind: 'required', message: 'Završna poruka je obavezna.' },
    );
    maxLength(path.completionMessage, 500, {
      message: 'Završna poruka može imati najviše 500 znakova.',
    });
    required(path.location, { message: 'Izaberite lokaciju na mapi.' });
    min(path.requiredParticipants, 2, { message: 'Potrebna su najmanje dva učesnika.' });
    max(path.requiredParticipants, 2_147_483_647, { message: 'Unesite najviše 2.147.483.647 učesnika.' });
    min(path.xpReward, 1, { message: 'XP nagrada mora biti veća od nule.' });
    max(path.xpReward, 2_147_483_647, { message: 'Unesite najviše 2.147.483.647 XP.' });
    validate(path.requiredParticipants, ({ value }) =>
      value() === null || Number.isInteger(value())
        ? null
        : { kind: 'integer', message: 'Broj učesnika mora biti ceo broj.' },
    );
    validate(path.xpReward, ({ value }) =>
      value() === null || Number.isInteger(value())
        ? null
        : { kind: 'integer', message: 'XP nagrada mora biti ceo broj.' },
    );
    validate(path.rangeInMeters, ({ value }) =>
      value() === null || Number(value()) > 0
        ? null
        : { kind: 'positive', message: 'Opseg u metrima mora biti veći od nule.' },
    );
  });

  ngOnInit(): void {
    const initial = this.initial();
    if (initial) {
      this.model.set({
        name: initial.name,
        start: initial.start,
        end: initial.end,
        requiredParticipants: initial.requiredParticipants,
        rangeInMeters: initial.rangeInMeters,
        xpReward: initial.xpReward,
        completionMessage: initial.completionMessage,
        location: initial.latitude !== null && initial.longitude !== null
          ? { latitude: initial.latitude, longitude: initial.longitude }
          : null,
      });
    }
  }

  protected submit(event: Event): void {
    event.preventDefault();
    if (!this.fields().valid()) {
      this.fields().markAsTouched();
      return;
    }
    const { name, start, end, requiredParticipants, rangeInMeters, xpReward, completionMessage, location } =
      this.model();
    if (
      this.pending() ||
      requiredParticipants === null ||
      rangeInMeters === null ||
      xpReward === null || location === null
    ) {
      return;
    }

    this.save.emit({
      name,
      start: this.withSeconds(start),
      end: this.withSeconds(end),
      requiredParticipants,
      rangeInMeters,
      xpReward,
      completionMessage,
      latitude: location.latitude,
      longitude: location.longitude,
    });
  }

  private withSeconds(time: string): string {
    return time.length === 5 ? `${time}:00` : time;
  }
}
