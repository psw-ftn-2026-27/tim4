import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { CoordinatesDto } from '../../../../shared/api/coordinates-dto';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map';
import { formatDateTime, formatKm, formatMinutes } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  PlaceReportDto,
  StoryRating,
  TourDetailsDto,
  TourPlanDto,
} from '../../api/exploration-api-types';
import {
  missingLabels,
  ratingBadges,
  ratingLabels,
  transportLabels,
} from '../../tour-browsing/tour-card/tour-card';
import {
  ChosenDeparture,
  PlanForm,
  WEEKDAY_NAMES,
  departureFromAddress,
  localNow,
  withOffset,
} from '../plan-form/plan-form';
import { StopList } from '../stop-list/stop-list';
import { TourPlanning } from '../tour-planning';

export const ratingMeanings: Record<StoryRating, string> = {
  Complete: 'U ovom terminu ne izostaje nijedna tačka ture.',
  Shortened: 'U ovom terminu izostaju samo tačke koje su sporedne za priču.',
  Incomplete:
    'U ovom terminu izostaje bar jedna tačka koja je ključna za priču ili u planu ostaje manje od dve tačke.',
};

// How the tour would go for a chosen departure: a buyer sees the whole adjusted path beside the
// original one, anyone else only the rating of the story. "Pokreni turu" on the tour's page opens
// it with ?leaveNow=true: the plan is then for this moment, and the tourist confirms it to start.
@Component({
  imports: [LocationMap, PlanForm, RouterLink, StopList],
  selector: 'app-tour-plan',
  styleUrl: './tour-plan.scss',
  templateUrl: './tour-plan.html',
})
export class TourPlan {
  private readonly router = inject(Router);
  private readonly tourPlanning = inject(TourPlanning);

  // The tour ID from the route tours/:id/plan.
  readonly id = input.required<string>();
  // The departure from the search, in the address: ?departure=2027-01-02T17:00&transport=Walking.
  readonly departure = input<string>();
  readonly transport = input<string>();
  // ?leaveNow=true in the address. The tour can be started only then, never for a later departure.
  readonly leaveNow = input<string>();
  protected readonly isLeavingNow = computed(() => this.leaveNow() === 'true');

  protected readonly tour = httpResource<TourDetailsDto>(
    () => `/api/exploration/tours/${this.id()}`,
  );

  protected readonly searched = computed(() =>
    this.isLeavingNow() ? null : departureFromAddress(this.departure(), this.transport()),
  );

  // What the last submitted form asked for. Every submit sets a new object, so the plan is asked
  // for again even when the values are the same.
  private readonly submitted = signal<ChosenDeparture | null>(null);
  protected readonly chosen = computed(() => this.submitted() ?? this.searched());

  // The places other tourists reported as closed that the tourist left out of the plan.
  private readonly omittedPlaceIds = signal<string[]>([]);

  protected readonly plan = httpResource<TourPlanDto>(() => {
    const chosen = this.chosen();
    if (chosen === null) {
      return undefined;
    }
    const departure = encodeURIComponent(withOffset(chosen.departure));
    const omitted = this.omittedPlaceIds().map((placeId) => `&omittedPlaceIds=${placeId}`);
    return `/api/exploration/tours/${this.id()}/plan?departure=${departure}&transport=${chosen.transport}${omitted.join('')}`;
  });

  // True once the tourist chose "Nastavi po starom" for the shown plan.
  private readonly reportsDismissed = signal(false);
  protected readonly reports = computed(() =>
    this.reportsDismissed() ? [] : (this.details()?.reports ?? []),
  );

  // The server answers 204 No Content when the tourist has no position, so the value is null.
  protected readonly position = httpResource<CoordinatesDto | null>(() =>
    this.isLeavingNow() ? '/api/positions/mine' : undefined,
  );

  protected readonly pending = signal(false);
  protected readonly startError = signal<string | null>(null);

  // The server answers 400 when it rejects the departure; any other failure can be tried again.
  protected readonly isRejected = computed(() => this.plan.statusCode() === 400);

  private readonly details = computed(() =>
    this.plan.hasValue() ? this.plan.value().details : null,
  );

  protected readonly missing = computed(() =>
    this.plan.hasValue() ? missingLabels(this.plan.value().missingKeyPoints) : [],
  );

  // "Plan za 02.01.2027. 17:00", and under it "subota · peške"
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

  protected readonly formatDateTime = formatDateTime;
  protected readonly formatKm = formatKm;
  protected readonly formatMinutes = formatMinutes;
  protected readonly serverMessage = serverMessage;

  protected showPlan(chosen: ChosenDeparture): void {
    this.omittedPlaceIds.set([]);
    this.requestPlan(chosen);
  }

  // "Prihvati izmenu plana": the same plan without the reported places.
  protected acceptReports(reports: PlaceReportDto[]): void {
    const reported = reports.map((report) => report.placeId);
    this.omittedPlaceIds.update((omitted) => [...omitted, ...reported]);
    this.requestAgain();
  }

  // "Nastavi po starom": the notice goes away and the plan stays.
  protected keepPlan(): void {
    this.reportsDismissed.set(true);
  }

  // The server rejects a departure in the past, so leaving now takes the time again.
  protected requestAgain(): void {
    const chosen = this.chosen();
    if (chosen !== null) {
      this.requestPlan(this.isLeavingNow() ? { ...chosen, departure: localNow() } : chosen);
    }
  }

  private requestPlan(chosen: ChosenDeparture): void {
    this.newLength.set(null);
    this.reportsDismissed.set(false);
    this.startError.set(null);
    // A new object, so the plan is asked for again even when nothing in it changed.
    this.submitted.set({ ...chosen });
  }

  // The server makes the plan once more for the moment of the start and saves it with the session.
  protected async startTour(position: CoordinatesDto): Promise<void> {
    const chosen = this.chosen();
    if (chosen === null || this.pending()) {
      return;
    }
    this.pending.set(true);
    this.startError.set(null);
    try {
      await this.tourPlanning.startTour({
        tourId: this.id(),
        latitude: position.latitude,
        longitude: position.longitude,
        transport: chosen.transport,
        moment: withOffset(localNow()),
        omittedPlaceIds: this.omittedPlaceIds(),
        // The reports the tourist answered with "Nastavi po starom", so they are not asked again.
        keptPlaceIds: this.reportsDismissed()
          ? (this.details()?.reports ?? []).map((report) => report.placeId)
          : [],
      });
      await this.router.navigate(['/exploration/active']);
    } catch (failure) {
      this.startError.set(serverMessage(failure, 'Turu nije moguće pokrenuti.'));
    } finally {
      this.pending.set(false);
    }
  }
}
