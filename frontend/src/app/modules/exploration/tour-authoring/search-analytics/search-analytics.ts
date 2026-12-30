import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormField, form, minDate, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { LocationMap, MapBounds, MapLocation, PinTone } from '../../../../shared/map/location-map';
import { formatDate, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  PriceRangeUsageDto,
  SearchAreaAnalyticsDto,
  SearchZoneDetailsDto,
  SearchZoneDto,
  SearchZoneStatsDto,
} from '../../api/exploration-api-types';
import { difficultyLabels } from '../../tour-browsing/tour-card/tour-card';

const today = new Date(new Date().toISOString().slice(0, 10));
const firstDay = new Date(today.getTime() - 29 * 86400000);

// Novi Sad, the part of the map the page shows before the author moves it.
const NOVI_SAD: MapBounds = { south: 45.2, west: 19.75, north: 45.32, east: 19.95 };

// "2026-12-21", the form the server reads a day in.
const toDay = (date: Date) => date.toISOString().slice(0, 10);

// The pin of a zone takes the colour of its level, from 1 to 4, the same as its card in the list.
const LEVEL_TONES: Record<number, PinTone> = { 1: 'muted', 2: 'social', 3: 'quiz', 4: 'next' };

// The author's view of where tourists search for tours and find few of them (E41). The area is
// the part of the map the author chose, the period a pair of days. The zones on the map are the
// underserved ones and those a tour published in the period covers; a click on a zone opens its
// details and offers a tour created from it. The page only reads.
@Component({
  imports: [FormField, LocationMap, RouterLink],
  selector: 'app-search-analytics',
  styleUrl: './search-analytics.scss',
  templateUrl: './search-analytics.html',
})
export class SearchAnalytics {
  protected readonly period = form(
    signal<{ from: Date | null; to: Date | null }>({ from: firstDay, to: today }),
    (path) => {
      required(path.from, { message: 'Izaberite početni dan.' });
      required(path.to, { message: 'Izaberite krajnji dan.' });
      minDate(path.to, ({ valueOf }) => valueOf(path.from) ?? undefined, {
        message: 'Kraj ne može biti pre početka.',
      });
    },
  );

  // The area and the period the figures on the page are for.
  private readonly applied = signal({ area: NOVI_SAD, from: toDay(firstDay), to: toDay(today) });

  protected readonly analytics = httpResource<SearchAreaAnalyticsDto>(() => {
    const { area, from, to } = this.applied();
    return (
      `/api/exploration/location-searches/analytics?south=${area.south}&west=${area.west}` +
      `&north=${area.north}&east=${area.east}&from=${from}&to=${to}`
    );
  });

  protected readonly selected = signal<SearchZoneDto | null>(null);

  // Read only while a zone is open.
  protected readonly details = httpResource<SearchZoneDetailsDto>(() => {
    const zone = this.selected();
    if (zone === null) {
      return undefined;
    }
    const { from, to } = this.applied();
    return `/api/exploration/location-searches/zones/${zone.row}/${zone.column}?from=${from}&to=${to}`;
  });

  protected readonly loadError = computed(() =>
    serverMessage(this.analytics.error(), 'Analitika pretraga nije učitana.'),
  );
  protected readonly detailsError = computed(() =>
    serverMessage(this.details.error(), 'Detalji zone nisu učitani.'),
  );

  // value() throws while the request has failed, so it is read only once there is one.
  protected readonly zones = computed(() =>
    this.analytics.hasValue() ? this.analytics.value().zones : [],
  );

  // One pin per zone, in its center, with the number of searches in it; a covered zone's number
  // starts with a check mark.
  protected readonly pins = computed<MapLocation[]>(() =>
    this.zones().map((stats) => ({
      latitude: stats.zone.centerLatitude,
      longitude: stats.zone.centerLongitude,
      name: this.zoneName(stats.zone),
      label: stats.coverage !== null ? `✓ ${stats.searchCount}` : String(stats.searchCount),
      tone: LEVEL_TONES[stats.level] ?? 'default',
    })),
  );

  // The author chooses the area by moving the map, so the map never fits its view to the zones: it
  // fits once, on the first draw, and keeps the view the author left it in.
  protected readonly fitKey = 'search-analytics';

  protected readonly view = signal<MapBounds | null>(null);
  protected readonly hovered = signal<number | null>(null);
  protected readonly focused = signal<number | null>(null);

  protected readonly activeIndex = computed(() => {
    const hovered = this.hovered();
    if (hovered !== null) {
      return hovered;
    }
    const selected = this.selected();
    const index = this.zones().findIndex((stats) => this.isSame(stats.zone, selected));
    return index === -1 ? null : index;
  });

  // The busiest week sets the full width of the trend bars.
  protected readonly busiestWeek = computed(() =>
    Math.max(
      1,
      ...(this.details.hasValue() ? this.details.value().weeklyTrend : []).map((week) => week.count),
    ),
  );

  // The form of a new tour starts with the most searched difficulty and tags of the zone.
  protected readonly createQuery = computed(() => {
    if (!this.details.hasValue()) {
      return null;
    }
    const details = this.details.value();
    return {
      zoneRow: details.zone.row,
      zoneColumn: details.zone.column,
      zoneLatitude: details.zone.centerLatitude,
      zoneLongitude: details.zone.centerLongitude,
      difficulty: details.topDifficulties[0]?.difficulty ?? null,
      tags: details.topTags
        .slice(0, 3)
        .map((usage) => usage.tag)
        .join(', '),
    };
  });

  protected readonly difficultyLabels = difficultyLabels;
  protected readonly formatDate = formatDate;

  protected applyPeriod(event: Event): void {
    event.preventDefault();
    if (!this.period().valid()) {
      this.period().markAsTouched();
      return;
    }
    const value = this.period().value();
    this.applied.update((applied) => ({
      ...applied,
      from: toDay(value.from!),
      to: toDay(value.to!),
    }));
    this.selected.set(null);
  }

  protected searchArea(): void {
    const view = this.view();
    if (view === null) {
      return;
    }
    this.applied.update((applied) => ({ ...applied, area: view }));
    this.view.set(null);
    this.selected.set(null);
  }

  // A second click on the open zone closes it.
  protected choose(stats: SearchZoneStatsDto): void {
    this.selected.set(this.isSame(stats.zone, this.selected()) ? null : stats.zone);
  }

  protected choosePin(index: number): void {
    const stats = this.zones()[index];
    if (stats !== undefined) {
      this.choose(stats);
    }
  }

  protected isOpen(stats: SearchZoneStatsDto): boolean {
    return this.isSame(stats.zone, this.selected());
  }

  protected zoneName(zone: SearchZoneDto): string {
    return `Zona kod ${zone.centerLatitude.toFixed(4)}, ${zone.centerLongitude.toFixed(4)}`;
  }

  protected average(value: number | null): string {
    return value === null ? '—' : formatNumber(value);
  }

  protected priceRange(usage: PriceRangeUsageDto): string {
    if (usage.priceFrom !== null && usage.priceTo !== null) {
      return `${usage.priceFrom}–${usage.priceTo} EC`;
    }
    return usage.priceFrom !== null ? `od ${usage.priceFrom} EC` : `do ${usage.priceTo} EC`;
  }

  private isSame(zone: SearchZoneDto, other: SearchZoneDto | null): boolean {
    return other !== null && zone.row === other.row && zone.column === other.column;
  }
}
