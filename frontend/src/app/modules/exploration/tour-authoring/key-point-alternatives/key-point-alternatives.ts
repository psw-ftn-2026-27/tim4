import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import { AlternativeDto, AuthoredTourDto, KeyPointDto } from '../../api/exploration-api-types';
import { AlternativeForm, AlternativeFormValue } from '../alternative-form/alternative-form';
import { TourAuthoring } from '../tour-authoring';

const EMPTY_ALTERNATIVE: AlternativeFormValue = { name: '', story: '', location: null };

// The places that can replace one key point, in order of priority, beside a map. A new one
// can be added in every state of the tour; the existing ones change only while it is a draft.
@Component({
  imports: [AlternativeForm, LocationMap, RouterLink],
  selector: 'app-key-point-alternatives',
  styleUrl: './key-point-alternatives.scss',
  templateUrl: './key-point-alternatives.html',
})
export class KeyPointAlternatives {
  private readonly tourAuthoring = inject(TourAuthoring);

  // The tour ID and the key point ID from the route mine/:id/key-points/:keyPointId/alternatives.
  readonly id = input.required<string>();
  readonly keyPointId = input.required<string>();

  // The alternatives carry neither the tour's state nor the key point's name and place, so those
  // come from the same two queries the other editor pages read.
  protected readonly tours = httpResource<AuthoredTourDto[]>(() => '/api/exploration/tours/mine');
  protected readonly keyPoints = httpResource<KeyPointDto[]>(
    () => `/api/exploration/tours/mine/${this.id()}/key-points`,
  );
  protected readonly alternatives = httpResource<AlternativeDto[]>(
    () => `/api/exploration/tours/mine/${this.id()}/key-points/${this.keyPointId()}/alternatives`,
  );

  protected readonly isDraft = computed(
    () =>
      (this.tours.value() ?? []).find((item) => item.tour.id === this.id())?.tour.status ===
      'Draft',
  );
  protected readonly keyPoint = computed(
    () => (this.keyPoints.value() ?? []).find((point) => point.id === this.keyPointId()) ?? null,
  );

  // The form is open while adding (no edited alternative) or editing (the edited alternative).
  protected readonly formOpen = signal(false);
  protected readonly editedAlternative = signal<AlternativeDto | null>(null);
  // The alternative waiting for the author to confirm its removal.
  protected readonly removedAlternative = signal<AlternativeDto | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  protected readonly form = form(signal<AlternativeFormValue>(EMPTY_ALTERNATIVE), (path) => {
    required(path.name, { message: 'Naziv je obavezan.' });
    required(path.story, { message: 'Priča je obavezna.' });
    required(path.location, { message: 'Izaberite lokaciju na mapi.' });
  });

  // The alternatives with their numbers, and the key point they replace as the last pin, so a
  // pin's position in this list is the alternative's position in the list on the left.
  protected readonly mapLocations = computed<MapLocation[]>(() => {
    const locations: MapLocation[] = (this.alternatives.value() ?? []).map(
      (alternative, index) => ({
        latitude: alternative.latitude,
        longitude: alternative.longitude,
        name: `${index + 1}. ${alternative.name}`,
        label: String(index + 1),
      }),
    );
    const keyPoint = this.keyPoint();
    if (keyPoint !== null) {
      locations.push({
        latitude: keyPoint.latitude,
        longitude: keyPoint.longitude,
        name: `Ključna tačka: ${keyPoint.name}`,
        label: 'Tačka',
        tone: 'next',
      });
    }
    return locations;
  });
  // The card or the pin under the mouse, and the card whose "Na mapi" was clicked.
  protected readonly hoveredIndex = signal<number | null>(null);
  protected readonly focusIndex = signal<number | null>(null);

  protected startAdd(): void {
    this.openForm(null, EMPTY_ALTERNATIVE);
  }

  protected startEdit(alternative: AlternativeDto): void {
    this.openForm(alternative, {
      name: alternative.name,
      story: alternative.story,
      location: { latitude: alternative.latitude, longitude: alternative.longitude },
    });
  }

  protected closeForm(): void {
    this.formOpen.set(false);
    this.editedAlternative.set(null);
    this.error.set(null);
    this.form().reset(EMPTY_ALTERNATIVE);
  }

  protected startRemove(alternative: AlternativeDto): void {
    this.error.set(null);
    this.notice.set(null);
    this.removedAlternative.set(alternative);
  }

  protected cancelRemove(): void {
    this.error.set(null);
    this.removedAlternative.set(null);
  }

  // The form calls it only when it is valid.
  protected async save(): Promise<void> {
    const { name, story, location } = this.form().value();
    if (location === null) {
      return;
    }
    const edited = this.editedAlternative();
    const dto = { name, story, latitude: location.latitude, longitude: location.longitude };
    const saved = await this.run(
      () =>
        edited === null
          ? this.tourAuthoring.addAlternative(this.id(), this.keyPointId(), dto)
          : this.tourAuthoring.changeAlternative(this.id(), this.keyPointId(), edited.id, dto),
      edited === null ? 'Alternativa je dodata.' : 'Alternativa je sačuvana.',
      'Alternativu nije moguće sačuvati.',
    );
    if (saved) {
      this.closeForm();
    }
  }

  // The position is counted from 1, the highest priority.
  protected async move(alternative: AlternativeDto, position: number): Promise<void> {
    await this.run(
      () =>
        this.tourAuthoring.moveAlternative(this.id(), this.keyPointId(), alternative.id, {
          position,
        }),
      `Alternativa „${alternative.name}“ je sada na mestu ${position}.`,
      'Redosled nije moguće promeniti.',
    );
  }

  protected async confirmRemove(alternative: AlternativeDto): Promise<void> {
    const removed = await this.run(
      () => this.tourAuthoring.removeAlternative(this.id(), this.keyPointId(), alternative.id),
      `Alternativa „${alternative.name}“ je uklonjena.`,
      'Alternativu nije moguće ukloniti.',
    );
    if (removed) {
      this.removedAlternative.set(null);
    }
  }

  private openForm(alternative: AlternativeDto | null, values: AlternativeFormValue): void {
    this.error.set(null);
    this.notice.set(null);
    this.editedAlternative.set(alternative);
    this.form().reset(values);
    this.formOpen.set(true);
  }

  // Runs one command and reloads the list; returns whether it succeeded.
  private async run(
    command: () => Promise<void>,
    success: string,
    fallback: string,
  ): Promise<boolean> {
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await command();
      this.notice.set(success);
      // The pins are about to change places, so an old position must not stay highlighted.
      this.hoveredIndex.set(null);
      this.focusIndex.set(null);
      this.alternatives.reload();
      return true;
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
      return false;
    } finally {
      this.pending.set(false);
    }
  }
}
