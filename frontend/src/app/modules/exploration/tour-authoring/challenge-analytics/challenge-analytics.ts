import { httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatMinutes, formatNumber, formatProgress } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { ChallengeFunnelDto } from '../../api/exploration-api-types';

// The challenge analytics of the author's published tour: its key points with a challenge as a
// funnel, in tour order, with the hardest one marked. The page only reads.
@Component({
  imports: [RouterLink],
  selector: 'app-challenge-analytics',
  styleUrl: './challenge-analytics.scss',
  templateUrl: './challenge-analytics.html',
})
export class ChallengeAnalytics {
  // The tour ID from the route mine/:id/analytics.
  readonly id = input.required<string>();

  protected readonly funnel = httpResource<ChallengeFunnelDto>(
    () => `/api/exploration/tours/mine/${this.id()}/challenge-analytics`,
  );

  protected readonly loadError = computed(() =>
    serverMessage(this.funnel.error(), 'Analitika nije učitana.'),
  );

  // The funnel bar of each step is as wide as its reached count against the largest one.
  protected readonly mostReached = computed(() =>
    Math.max(0, ...(this.funnel.value()?.steps ?? []).map((step) => step.reachedCount)),
  );

  protected readonly formatMinutes = formatMinutes;
  protected readonly formatProgress = formatProgress;

  // "37,5%" from a share between 0 and 1.
  protected rate(share: number): string {
    return `${formatNumber(share * 100)}%`;
  }
}
