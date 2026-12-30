import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { LocationMap, MapCoordinates, MapLocation, MapPolygon } from '../../../../shared/map/location-map';
import { formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { DistrictChallengeKind, DistrictChallengeOptionDto } from '../../api/district-api-types';
import { AdminTabs } from '../../quiz-authoring/admin-tabs/admin-tabs';
import { cityDistrictBoundaries } from '../../districts/novi-sad-boundaries';
import { DistrictAuthoring } from '../district-authoring';

@Component({
  imports: [AdminTabs, FormField, LocationMap],
  templateUrl: './create-district.html',
  styleUrl: './create-district.scss',
})
export class CreateDistrict {
  private readonly authoring = inject(DistrictAuthoring);
  private readonly model = signal({ name: '', description: '', areaId: '' });
  protected readonly fields = form(this.model, (path) => {
    required(path.name, { message: 'Unesite naziv kvarta.' });
    required(path.description, { message: 'Unesite opis kvarta.' });
  });
  protected readonly boundary = signal<MapCoordinates[]>([]);
  protected readonly officialBoundary = signal<string | null>(null);
  protected readonly cityDistrictBoundaries = cityDistrictBoundaries;
  protected readonly selected = signal<string[]>([]);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly number = formatNumber;
  protected readonly kindLabels: Record<DistrictChallengeKind, string> = {
    quiz: 'kviz',
    location: 'lokacijski',
    social: 'društveni',
  };
  protected readonly options = httpResource<DistrictChallengeOptionDto[]>(
    () => '/api/games/districts/available-challenges',
  );
  protected readonly polygons = computed<MapPolygon[]>(() => [
    { id: 'draft', points: this.boundary(), tone: 'default' },
  ]);
  protected readonly pins = computed<MapLocation[]>(() =>
    (this.options.hasValue() ? this.options.value() : []).map((challenge) => ({
      ...challenge,
      tone: this.selected().includes(challenge.id) ? 'owned' : challenge.kind,
    })),
  );

  protected addPoint(point: MapCoordinates): void {
    if (!this.pending()) {
      this.boundary.update((points) => [...points, point]);
    }
  }

  protected undoPoint(): void {
    this.boundary.update((points) => points.slice(0, -1));
  }

  protected useCityBoundary(): void {
    const area = this.cityDistrictBoundaries.find((item) => item.id === this.fields.areaId().value());
    if (area === undefined || this.pending()) {
      return;
    }

    this.officialBoundary.set(area.id);
    this.boundary.set(area.points.map(([latitude, longitude]) => ({ latitude, longitude })));
    if (!this.fields.name().value()) {
      this.fields.name().value.set(area.name);
    }
  }

  protected drawBoundary(): void {
    this.officialBoundary.set(null);
    this.boundary.set([]);
  }

  protected selectPin(index: number): void {
    const challenge = this.options.hasValue() ? this.options.value()[index] : undefined;
    if (challenge !== undefined) {
      this.toggleChallenge(challenge.id);
    }
  }

  protected toggleChallenge(id: string): void {
    if (!this.pending()) {
      this.selected.update((ids) => ids.includes(id) ? ids.filter((item) => item !== id) : [...ids, id]);
    }
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    if (this.pending()) {
      return;
    }
    this.notice.set(null);
    this.error.set(null);
    if (this.fields().invalid()) {
      this.fields().markAsTouched();
      return;
    }
    if (this.boundary().length < 3 || this.selected().length < 5) {
      this.error.set('Označite bar tri tačke granice i izaberite najmanje pet izazova.');
      return;
    }

    this.pending.set(true);
    const { name, description } = this.model();
    const content = { name, description, boundary: this.boundary(), challengeIds: this.selected() };
    try {
      await this.authoring.create(content);
      this.notice.set(`Kvart „${content.name}” je sačuvan.`);
      this.fields().reset({ name: '', description: '', areaId: '' });
      this.drawBoundary();
      this.selected.set([]);
      this.options.reload();
    } catch (error: unknown) {
      this.error.set(serverMessage(error, 'Kvart nije sačuvan. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }
}
