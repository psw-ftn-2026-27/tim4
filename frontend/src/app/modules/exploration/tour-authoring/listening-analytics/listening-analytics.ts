import { httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatNumber, formatProgress } from '../../../../shared/util/format';
import {
  KeyPointListeningAnalyticsDto,
  TourListeningAnalyticsDto,
} from '../../api/exploration-api-types';
import { SOURCE_LABELS } from '../narration-takes/narration-takes';

// One strip of a story's heatmap: the stretch of the story it covers and how many tourists
// stopped listening in it.
interface HeatmapStrip {
  from: string;
  to: string;
  stops: number;
  // From 0 (no stops) to 1 (the most stops of the story), the strip's colour strength.
  strength: number;
}

// How tourists listen to the stories of the author's published tour: six figures for each key
// point with a story, the author's own voice against generated audio, the weakest story, and
// where in each story listeners stop. The server computes every figure; the page only shows them.
@Component({
  imports: [RouterLink],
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
      from: formatNumber(index * partSeconds),
      to: formatNumber((index + 1) * partSeconds),
      stops,
      strength: most === 0 ? 0 : stops / most,
    }));
  }
}
