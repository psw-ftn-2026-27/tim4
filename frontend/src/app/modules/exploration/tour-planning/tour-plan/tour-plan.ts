import { httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map';
import { formatDateTime, formatKm, formatMinutes } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { StoryRating, TourDetailsDto, TourPlanDto } from '../../api/exploration-api-types';
import { transportLabels } from '../../tour-browsing/tour-card/tour-card';
import { ChosenDeparture, PlanForm, WEEKDAY_NAMES } from '../plan-form/plan-form';
import { StopList } from '../stop-list/stop-list';

export const ratingBadges: Record<StoryRating, string> = {
  Complete: 'badge badge--success',
  Shortened: 'badge badge--draft',
  Incomplete: 'badge badge--failed',
};

export const ratingLabels: Record<StoryRating, string> = {
  Complete: '✓ Celovita priča',
  Shortened: '◐ Skraćena priča',
  Incomplete: '⚠ Necelovita priča',
};

export const ratingMeanings: Record<StoryRating, string> = {
  Complete: 'U ovom terminu ne izostaje nijedna tačka ture.',
  Shortened: 'U ovom terminu izostaju samo tačke koje su sporedne za priču.',
  Incomplete:
    'U ovom terminu izostaje bar jedna tačka koja je ključna za priču ili u planu ostaje manje od dve tačke.',
};

// How the tour would go for a chosen departure: a buyer sees the whole adjusted path beside the
// original one, anyone else only the rating of the story. Nothing is saved.
@Component({
  imports: [LocationMap, PlanForm, RouterLink, StopList],
  selector: 'app-tour-plan',
  styleUrl: './tour-plan.scss',
  templateUrl: './tour-plan.html',
})
export class TourPlan {
  // The tour ID from the route tours/:id/plan.
  readonly id = input.required<string>();

  protected readonly tour = httpResource<TourDetailsDto>(
    () => `/api/exploration/tours/${this.id()}`,
  );

  // What the last submitted form asked for. Every submit sets a new object, so the plan is asked
  // for again even when the values are the same.
  protected readonly chosen = signal<ChosenDeparture | null>(null);

  protected readonly plan = httpResource<TourPlanDto>(() => {
    const chosen = this.chosen();
    if (chosen === null) {
      return undefined;
    }
    const departure = encodeURIComponent(withOffset(chosen.departure));
    return `/api/exploration/tours/${this.id()}/plan?departure=${departure}&transport=${chosen.transport}`;
  });

  // The server answers 400 when it rejects the departure; any other failure can be tried again.
  protected readonly isRejected = computed(() => this.plan.statusCode() === 400);

  private readonly details = computed(() =>
    this.plan.hasValue() ? this.plan.value().details : null,
  );

  // "Plan za 02.01.2027. 17:00", and under it "subota · 5:00 PM · peške"
  protected readonly heading = computed(() => {
    const chosen = this.chosen();
    if (chosen === null) {
      return null;
    }
    const { departure, transport } = chosen;
    return {
      title: `Plan za ${formatDateTime(departure)}`,
      facts: [
        WEEKDAY_NAMES[new Date(departure).getDay()],
        twelveHourTime(departure),
        transportLabels[transport].toLowerCase(),
      ],
    };
  });

  // The author's time for the planned way of travel.
  protected readonly originalMinutes = computed(() => {
    const times = this.tour.hasValue() ? this.tour.value().transportTimes : [];
    return times.find((time) => time.transport === this.details()?.transport)?.minutes ?? null;
  });

  protected readonly originalLocations = computed<MapLocation[]>(() =>
    (this.tour.hasValue() ? this.tour.value().keyPoints : []).map((keyPoint, index) => ({
      latitude: keyPoint.latitude,
      longitude: keyPoint.longitude,
      name: keyPoint.name,
      label: String(index + 1),
    })),
  );

  // The visited places in order. A pin keeps the number its key point has in the list, so a
  // dropped one leaves a gap.
  protected readonly adjustedLocations = computed<MapLocation[]>(() =>
    (this.details()?.stops ?? []).flatMap((stop, index) =>
      stop.location === null
        ? []
        : [
            {
              latitude: stop.location.latitude,
              longitude: stop.location.longitude,
              name: stop.alternativeName ?? stop.keyPointName,
              label: stop.outcome === 'Replaced' ? `⇄ ${index + 1}` : String(index + 1),
            },
          ],
    ),
  );

  // When every key point stays, the plan is the original tour, so there is nothing to compare.
  protected readonly isAdjusted = computed(() =>
    (this.details()?.stops ?? []).some((stop) => stop.outcome !== 'Kept'),
  );

  // A path needs two places. With fewer the tour cannot be toured at the chosen departure, so the
  // page shows only why.
  protected readonly hasPath = computed(() => this.adjustedLocations().length >= 2);

  // Null until the map of the adjusted path, shown only for an adjusted plan, sends its length
  // along the roads.
  protected readonly newLength = signal<number | null>(null);
  protected readonly newLengthText = computed(() => {
    const length = this.newLength();
    return length === null ? 'računa se…' : formatKm(length);
  });

  protected readonly ratingBadges = ratingBadges;
  protected readonly ratingLabels = ratingLabels;
  protected readonly ratingMeanings = ratingMeanings;

  protected readonly formatKm = formatKm;
  protected readonly formatMinutes = formatMinutes;
  protected readonly serverMessage = serverMessage;

  protected showPlan(chosen: ChosenDeparture): void {
    this.newLength.set(null);
    this.chosen.set(chosen);
  }
}

// "5:00 PM", the way a browser set to English shows the time field.
function twelveHourTime(departure: string): string {
  const hour = Number(departure.slice(11, 13));
  return `${hour % 12 || 12}:${departure.slice(14, 16)} ${hour < 12 ? 'AM' : 'PM'}`;
}

// "2027-01-02T17:00" becomes "2027-01-02T17:00:00+01:00", with the browser's offset on that date,
// which differs between summer and winter.
function withOffset(departure: string): string {
  // getTimezoneOffset counts minutes from local time to UTC, so east of Greenwich is negative.
  const offset = -new Date(departure).getTimezoneOffset();
  const pad = (value: number) => String(value).padStart(2, '0');
  const hours = pad(Math.floor(Math.abs(offset) / 60));
  const minutes = pad(Math.abs(offset) % 60);
  return `${departure}:00${offset < 0 ? '-' : '+'}${hours}:${minutes}`;
}
