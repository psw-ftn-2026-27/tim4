import { httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { decodePeaks } from '../../../../shared/audio/decode-peaks';
import { formatNumber, formatProgress } from '../../../../shared/util/format';
import {
  KeyPointListeningAnalyticsDto,
  TourListeningAnalyticsDto,
} from '../../api/exploration-api-types';
import { HeatmapStrip, ListeningDetail } from '../listening-detail/listening-detail';
import { SOURCE_LABELS } from '../narration-takes/narration-takes';
import { DecodedSound } from '../take-preview/take-preview';

// How many bars the waveform has.
const PEAK_COUNT = 160;

// How tourists listen to the stories of the author's published tour: six figures for each key
// point with a story, the author's own voice against generated audio, the weakest story, and
// where in each story listeners stop. The server computes every figure; the page only shows them.
// A row opens to the story's waveform with its heatmap under it, to hear where tourists stop.
@Component({
  imports: [ListeningDetail, RouterLink],
  selector: 'app-listening-analytics',
  styleUrl: './listening-analytics.scss',
  templateUrl: './listening-analytics.html',
})
export class ListeningAnalytics {
  // The tour ID from the route mine/:id/listening.
  readonly id = input.required<string>();

  protected readonly analytics = httpResource<TourListeningAnalyticsDto>(
    () => `/api/exploration/tours/mine/${this.id()}/listening-analytics`,
  );

  protected readonly keyPoints = computed(() =>
    this.analytics.hasValue() ? this.analytics.value().keyPoints : [],
  );

  // The key point whose row is open; one at a time.
  protected readonly openKeyPointId = signal<string | null>(null);
  // Each story's waveform, read once from its sound when its row first opens.
  protected readonly sounds = signal<Record<string, DecodedSound>>({});
  protected readonly failedSounds = signal<string[]>([]);

  protected readonly sourceLabels = SOURCE_LABELS;
  protected readonly formatNumber = formatNumber;

  // A rate or a share between 0 and 1 as "40%"; "—" while there is nothing to count.
  protected percent(value: number | null): string {
    return value === null ? '—' : formatProgress(value, 1);
  }

  protected seconds(value: number | null): string {
    return value === null ? '—' : `${formatNumber(value)} s`;
  }

  protected isWeakest(keyPoint: KeyPointListeningAnalyticsDto): boolean {
    return this.analytics.value()?.weakestKeyPointId === keyPoint.keyPointId;
  }

  // The server splits the story into equal parts and counts the stops in each one.
  protected strips(keyPoint: KeyPointListeningAnalyticsDto): HeatmapStrip[] {
    const parts = keyPoint.stopHeatmap.length;
    const most = Math.max(...keyPoint.stopHeatmap);
    const partSeconds = keyPoint.durationInSeconds / parts;
    return keyPoint.stopHeatmap.map((stops, index) => ({
      start: index * partSeconds,
      from: formatNumber(index * partSeconds),
      to: formatNumber((index + 1) * partSeconds),
      stops,
      strength: most === 0 ? 0 : stops / most,
    }));
  }

  protected async toggle(keyPoint: KeyPointListeningAnalyticsDto): Promise<void> {
    if (this.openKeyPointId() === keyPoint.keyPointId) {
      this.openKeyPointId.set(null);
      return;
    }
    this.openKeyPointId.set(keyPoint.keyPointId);
    await this.readSound(keyPoint);
  }

  private async readSound(keyPoint: KeyPointListeningAnalyticsDto): Promise<void> {
    const id = keyPoint.keyPointId;
    if (this.sounds()[id] || this.failedSounds().includes(id)) {
      return;
    }
    try {
      const decoded = await decodePeaks(
        `/api/exploration/narration-audio/${keyPoint.audioFileName}`,
        PEAK_COUNT,
      );
      this.sounds.update((sounds) => ({ ...sounds, [id]: decoded }));
    } catch {
      this.failedSounds.update((failed) => [...failed, id]);
    }
  }
}
