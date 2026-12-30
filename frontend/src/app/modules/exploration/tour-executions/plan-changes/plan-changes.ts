import { Component, computed, input, output } from '@angular/core';
import { formatKm, formatMinutes } from '../../../../shared/util/format';
import {
  ActivePlanDto,
  ActiveStopDto,
  UnavailabilityReason,
} from '../../api/exploration-api-types';
import { ratingBadges, ratingLabels } from '../../tour-browsing/tour-card/tour-card';

// A place the tourist reported or left out, by the name the plan showed it under.
export interface ClosedPlace {
  name: string;
  reason: UnavailabilityReason;
}

export const reasonLabels: Record<UnavailabilityReason, string> = {
  TemporarilyClosed: 'zatvoreno do daljnjeg',
  OutOfSeason: 'van sezone',
  OutsideOpeningHours: 'ne radi u vreme kada biste stigli',
  ClosesBeforeStayEnds: 'zatvara se ubrzo posle vašeg dolaska',
  ReportedClosed: 'prijavljeno kao zatvoreno',
};

// What a change of the plan did to the tour in progress: every key point whose place is not the
// same as before and why, and what is left of the path.
@Component({
  selector: 'app-plan-changes',
  styleUrl: './plan-changes.scss',
  templateUrl: './plan-changes.html',
})
export class PlanChanges {
  readonly before = input.required<ActivePlanDto>();
  readonly plan = input.required<ActivePlanDto>();
  readonly closedPlaces = input.required<ClosedPlace[]>();
  readonly remainingKm = input.required<number>();

  readonly dismissed = output<void>();

  protected readonly changes = computed(() =>
    this.plan().stops.flatMap((stop) => {
      const old = this.before().stops.find((item) => item.keyPointId === stop.keyPointId);
      const from = old === undefined ? null : visitedName(old);
      const to = visitedName(stop);
      return from === to ? [] : [this.changeText(from, to, stop.reason)];
    }),
  );

  protected readonly ratingBadges = ratingBadges;
  protected readonly ratingLabels = ratingLabels;
  protected readonly formatKm = formatKm;
  protected readonly formatMinutes = formatMinutes;

  private changeText(
    from: string | null,
    to: string | null,
    stopReason: UnavailabilityReason | null,
  ): string {
    if (from === null) {
      return `„${to}“ je ponovo u planu.`;
    }
    // The stop knows only why its key point is not visited, not why its alternative no longer is.
    const reason = this.closedPlaces().find((place) => place.name === from)?.reason ?? stopReason;
    const why = reason === null ? '' : `: ${reasonLabels[reason]}`;
    return to === null ? `„${from}“ izostaje${why}.` : `Umesto „${from}“ obilazite „${to}“${why}.`;
  }
}

// The place the tourist visits for a key point, or null when the plan drops it.
function visitedName(stop: ActiveStopDto): string | null {
  return stop.outcome === 'Dropped' ? null : (stop.alternativeName ?? stop.keyPointName);
}
