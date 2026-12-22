import { httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { decodePeaks } from '../../../../shared/audio/decode-peaks';
import {
  KeyPointNarrationDto,
  KeyPointWithDetailsDto,
  NarrationTakeDto,
} from '../../api/exploration-api-types';
import { DecodedSound, TakePreview } from '../take-preview/take-preview';

// How many bars each waveform has.
const PEAK_COUNT = 160;

// One of the two compared versions, as the template shows it.
interface ComparedTake {
  take: NarrationTakeDto;
  number: number;
}

// The author listens to two versions of a key point's story side by side, each with its waveform,
// to choose the one tourists hear on the story page.
@Component({
  imports: [FormField, RouterLink, TakePreview],
  selector: 'app-narration-compare',
  styleUrl: './narration-compare.scss',
  templateUrl: './narration-compare.html',
})
export class NarrationCompare {
  // The tour ID and the key point ID from the route mine/:id/key-points/:keyPointId/narration/compare.
  readonly id = input.required<string>();
  readonly keyPointId = input.required<string>();

  protected readonly keyPoint = httpResource<KeyPointWithDetailsDto>(
    () => `/api/exploration/tours/mine/${this.id()}/key-points/${this.keyPointId()}/details`,
  );
  protected readonly narrations = httpResource<KeyPointNarrationDto[]>(
    () => `/api/exploration/tours/mine/${this.id()}/narrations`,
  );

  protected readonly narration = computed(
    () => this.narrations.value()?.find((story) => story.keyPointId === this.keyPointId()) ?? null,
  );
  protected readonly takes = computed(() => this.narration()?.takes ?? []);

  // The IDs of the two chosen takes; empty until the author chooses.
  protected readonly choice = form(signal({ first: '', second: '' }));

  protected readonly compared = computed(() =>
    [this.choice.first().value(), this.choice.second().value()].map((takeId) => this.find(takeId)),
  );

  // Each take's waveform, read once from its sound and kept while the page is open.
  protected readonly sounds = signal<Record<string, DecodedSound>>({});
  protected readonly failedSounds = signal<string[]>([]);

  protected isActive(take: NarrationTakeDto): boolean {
    return take.id === this.narration()?.activeTakeId;
  }

  protected async onChoose(): Promise<void> {
    for (const compared of this.compared()) {
      if (compared !== null) {
        await this.readSound(compared.take);
      }
    }
  }

  private find(takeId: string): ComparedTake | null {
    const index = this.takes().findIndex((take) => take.id === takeId);
    return index < 0 ? null : { take: this.takes()[index], number: index + 1 };
  }

  private async readSound(take: NarrationTakeDto): Promise<void> {
    if (this.sounds()[take.id] || this.failedSounds().includes(take.id)) {
      return;
    }
    try {
      const decoded = await decodePeaks(
        `/api/exploration/narration-audio/${take.audioFileName}`,
        PEAK_COUNT,
      );
      this.sounds.update((sounds) => ({ ...sounds, [take.id]: decoded }));
    } catch {
      this.failedSounds.update((failed) => [...failed, take.id]);
    }
  }
}
