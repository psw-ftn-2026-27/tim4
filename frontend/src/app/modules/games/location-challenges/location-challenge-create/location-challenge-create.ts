import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, maxLength, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { ImageUpload } from '../../../../shared/image-upload/image-upload';
import { LocationMap, MapCoordinates } from '../../../../shared/map/location-map';
import { formatNumber } from '../../../../shared/util/format';
import { challengeMessage, LocationChallengeAuthoring } from '../location-challenge-authoring';

interface PointEntry {
  key: number;
  location: MapCoordinates | null;
  image: File | null;
}

@Component({
  imports: [FormField, ImageUpload, LocationMap, RouterLink],
  selector: 'app-location-challenge-create',
  templateUrl: './location-challenge-create.html',
})
export class LocationChallengeCreate {
  private readonly auth = inject(Auth);
  private readonly authoring = inject(LocationChallengeAuthoring);
  private readonly router = inject(Router);
  private nextPointKey = 1;

  protected readonly user = this.auth.user;
  protected readonly isAdministrator = computed(
    () => this.user()?.roles.includes('administrator') ?? false,
  );
  protected readonly challengeForm = form(
    signal({ name: '', start: null as MapCoordinates | null, xpReward: null as number | null }),
    (path) => {
      validate(path.name, ({ value }) =>
        value().trim() ? null : { kind: 'required', message: 'Naziv izazova je obavezan.' },
      );
      maxLength(path.name, 200, { message: 'Naziv može imati najviše 200 znakova.' });
      required(path.start, { message: 'Izaberite početnu lokaciju.' });
      required(path.xpReward, { message: 'Unesite XP nagradu.' });
      min(path.xpReward, 1, { message: 'XP nagrada mora biti veća od nule.' });
      validate(path.xpReward, ({ value }) => {
        const xp = value();
        return xp === null || (Number.isInteger(xp) && xp <= 2_147_483_647)
          ? null
          : { kind: 'integer', message: 'Unesite ceo broj do 2.147.483.647.' };
      });
    },
  );
  protected readonly points = signal<PointEntry[]>([{ key: 0, location: null, image: null }]);
  private readonly photoBytes = computed(() =>
    this.points().reduce((total, point) => total + (point.image?.size ?? 0), 0),
  );
  protected readonly photoSize = computed(() => formatNumber(this.photoBytes() / (1024 * 1024)));
  // The server limits the whole multipart request. Reserve space for fields and part headers.
  protected readonly tooLarge = computed(() =>
    this.photoBytes() + (this.points().length + 1) * 1024 > 6 * 1024 * 1024,
  );
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly submitted = signal(false);

  protected addPoint(): void {
    this.points.update((points) => [
      ...points,
      { key: this.nextPointKey++, location: null, image: null },
    ]);
  }

  protected removePoint(key: number): void {
    this.error.set(null);
    this.points.update((points) => points.filter((point) => point.key !== key));
  }

  protected setLocation(key: number, location: MapCoordinates): void {
    this.points.update((points) =>
      points.map((point) => (point.key === key ? { ...point, location } : point)),
    );
  }

  protected setImage(key: number, image: File | null): void {
    this.error.set(null);
    this.points.update((points) =>
      points.map((point) => (point.key === key ? { ...point, image } : point)),
    );
  }

  protected async save(): Promise<void> {
    if (this.pending()) return;
    this.error.set(null);
    this.submitted.set(true);
    this.challengeForm().markAsTouched();
    const { name, start, xpReward } = this.challengeForm().value();
    if (this.challengeForm().invalid() || !start || xpReward === null || this.tooLarge()) return;

    const points = [];
    for (const point of this.points()) {
      if (!point.location || !point.image) return;
      points.push({ ...point.location, image: point.image });
    }

    this.pending.set(true);
    try {
      const id = await this.authoring.create({
        name: name.trim(),
        startLatitude: start.latitude,
        startLongitude: start.longitude,
        xpReward,
        points,
      });
      await this.router.navigate(['/games/location-challenges', id]);
    } catch (failure) {
      if (failure instanceof HttpErrorResponse && failure.status === 413) {
        this.error.set('Zahtev je veći od 6 MiB. Izaberite manje fotografije.');
      } else {
        this.error.set(challengeMessage(failure, 'Čuvanje lokacijskog izazova nije uspelo.'));
      }
    } finally {
      this.pending.set(false);
    }
  }
}
