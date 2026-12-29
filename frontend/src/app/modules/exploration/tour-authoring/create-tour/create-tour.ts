import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourDifficulty } from '../../api/exploration-api-types';
import { TourAuthoring } from '../tour-authoring';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-create-tour',
  styleUrl: './create-tour.scss',
  templateUrl: './create-tour.html',
})
export class CreateTour implements OnInit {
  // Set only when the author comes from a zone of the search analytics (search-analytics), as
  // query parameters: the zone, its center for the map of key points, and the most searched
  // difficulty and tags as suggestions.
  readonly zoneRow = input<string>();
  readonly zoneColumn = input<string>();
  readonly zoneLatitude = input<string>();
  readonly zoneLongitude = input<string>();
  readonly difficulty = input<string>();
  readonly tags = input<string>();

  private readonly tourAuthoring = inject(TourAuthoring);
  private readonly router = inject(Router);

  protected readonly form = form(
    signal({
      name: '',
      description: '',
      difficulty: 'Easy' as TourDifficulty,
      tags: '',
      groupSizeMin: 1,
      groupSizeMax: 10,
    }),
    (path) => {
      required(path.name, { message: 'Unesite naziv ture.' });
      required(path.description, { message: 'Unesite opis ture.' });
      required(path.groupSizeMin, { message: 'Unesite najmanju grupu.' });
      min(path.groupSizeMin, 1, { message: 'Grupa ima bar jednu osobu.' });
      required(path.groupSizeMax, { message: 'Unesite najveću grupu.' });
      min(path.groupSizeMax, 1, { message: 'Grupa ima bar jednu osobu.' });
    },
  );

  protected readonly fromZone = computed(
    () => this.zoneRow() !== undefined && this.zoneColumn() !== undefined,
  );

  protected readonly descriptionLength = computed(() => this.form.description().value().length);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    const difficulty = this.difficulty();
    if (difficulty === 'Easy' || difficulty === 'Moderate' || difficulty === 'Hard') {
      this.form.difficulty().value.set(difficulty);
    }
    const tags = this.tags();
    if (tags !== undefined) {
      this.form.tags().value.set(tags);
    }
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.form().valid()) {
      this.form().markAsTouched();
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      const tour = await this.tourAuthoring.create({
        name: this.form.name().value(),
        description: this.form.description().value(),
        difficulty: this.form.difficulty().value(),
        tags: this.form
          .tags()
          .value()
          .split(',')
          .map((tag) => tag.trim())
          .filter((tag) => tag !== ''),
        recommendedGroupSizeMin: this.form.groupSizeMin().value(),
        recommendedGroupSizeMax: this.form.groupSizeMax().value(),
        sourceZoneRow: this.fromZone() ? Number(this.zoneRow()) : null,
        sourceZoneColumn: this.fromZone() ? Number(this.zoneColumn()) : null,
      });
      // The next thing a new tour needs is its key points; the map of a tour from a zone starts there.
      await this.router.navigate(['/exploration/mine', tour.id, 'key-points'], {
        queryParams: this.fromZone()
          ? { zoneLatitude: this.zoneLatitude(), zoneLongitude: this.zoneLongitude() }
          : {},
      });
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Tura nije napravljena. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }
}
