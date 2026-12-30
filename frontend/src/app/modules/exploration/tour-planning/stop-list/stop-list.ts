import { Component, computed, input } from '@angular/core';
import { formatDate } from '../../../../shared/util/format';
import { PlannedStopDto, PlannedStopOutcome } from '../../api/exploration-api-types';
import { markLabel } from '../../tour-authoring/availability-row/availability-row';

export const outcomeBadges: Record<PlannedStopOutcome, string> = {
  Kept: 'badge badge--success',
  Replaced: 'badge badge--draft',
  Dropped: 'badge badge--muted',
};

export const outcomeLabels: Record<PlannedStopOutcome, string> = {
  Kept: '✓ Ostaje',
  Replaced: '⇄ Zamenjena',
  Dropped: '✕ Izbačena',
};

// Every key point of the tour, in tour order: what the plan does with it and why. A time is shown
// only where it explains a change, because the tourist stays at each place as long as they like.
@Component({
  selector: 'app-stop-list',
  styleUrl: './stop-list.scss',
  templateUrl: './stop-list.html',
})
export class StopList {
  readonly stops = input.required<PlannedStopDto[]>();
  // The local clock time the plan starts at; an arrival on another day is shown with its date.
  readonly departure = input.required<string>();

  protected readonly rows = computed(() =>
    this.stops().map((stop) => ({
      stop,
      reason: reasonText(stop, this.departure()),
    })),
  );

  protected readonly outcomeBadges = outcomeBadges;
  protected readonly outcomeLabels = outcomeLabels;
  protected readonly markLabel = markLabel;
}

// Why the key point is not visited, or null for a kept one.
function reasonText(stop: PlannedStopDto, departure: string): string | null {
  const arrival = arrivalText(stop.keyPointArrival, departure);
  switch (stop.reason) {
    case 'TemporarilyClosed':
      return 'privremeno je zatvorena';
    case 'OutOfSeason':
      return 'van sezone je';
    case 'OutsideOpeningHours':
      return `ne radi oko ${arrival}, kada biste stigli`;
    case 'ClosesBeforeStayEnds':
      return `stigli biste oko ${arrival}, a zatvara se ubrzo posle toga`;
    case 'ReportedClosed':
      return 'prijavljena je kao zatvorena';
    case null:
      return null;
  }
}

// "17:12", or "03.01.2027. 00:12" on another day than the departure. The server sends a clock
// time without an offset; it is read and written as UTC only to round it, so no time zone moves it.
function arrivalText(arrival: string, departure: string): string {
  const halfMinute = 30_000;
  const rounded = new Date(new Date(`${arrival}Z`).getTime() + halfMinute).toISOString();
  const time = rounded.slice(11, 16);
  const day = rounded.slice(0, 10);
  return day === departure.slice(0, 10) ? time : `${formatDate(`${day}T00:00`)} ${time}`;
}
