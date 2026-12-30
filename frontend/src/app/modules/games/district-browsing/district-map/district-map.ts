import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, max, maxLength, min, minLength, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { LocationMap, MapAttribution, MapBounds, MapCoordinates, MapPolygon } from '../../../../shared/map/location-map';
import { formatDate, formatDateTime, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { DistrictChallengeKind, DistrictDetailsDto, DistrictMapDto, DistrictStatus } from '../../api/district-api-types';
import { cityDistrictBoundaries } from '../../districts/novi-sad-boundaries';
import { serbiaAreas } from '../../districts/serbia-boundaries';
import { serbiaCityAreas } from '../../districts/serbia-city-boundaries';
import { DistrictBrowsing } from '../district-browsing';

const NeighbourhoodZoom = 11;
const SerbiaBounds: MapBounds = { south: 42.22, north: 46.20, west: 18.80, east: 23.02 };

function mapCoordinates(points: readonly (readonly [number, number])[]): MapCoordinates[] {
  return points.map(([latitude, longitude]) => ({ latitude, longitude }));
}

@Component({
  imports: [FormField, LocationMap, RouterLink],
  templateUrl: './district-map.html',
  styleUrl: './district-map.scss',
})
export class DistrictMap {
  private readonly browsing = inject(DistrictBrowsing);
  private readonly countryPolygons: MapPolygon[] = serbiaAreas.flatMap((area) =>
    area.polygons.map(([outer, ...holes]) => ({
      id: area.id,
      tone: 'unowned',
      points: mapCoordinates(outer),
      holes: holes.map(mapCoordinates),
    })),
  );
  private readonly grbavica = cityDistrictBoundaries.find((area) => area.id === 'grbavica-streets')!;
  private readonly cityPolygons: MapPolygon[] = [
    ...serbiaCityAreas.flatMap((area) =>
      area.polygons.map(([outer, ...holes]): MapPolygon => ({
        id: area.id,
        tone: 'unowned',
        points: mapCoordinates(outer),
        holes: holes.map(mapCoordinates),
      })),
    ),
    { id: this.grbavica.id, tone: 'unowned', points: mapCoordinates(this.grbavica.points) },
  ];
  protected readonly mapZoom = signal(0);
  protected readonly showNeighbourhoods = computed(() => this.mapZoom() >= NeighbourhoodZoom);
  protected readonly municipalityAttribution: MapAttribution = {
    label: 'geoBoundaries',
    url: 'https://www.geoboundaries.org/',
  };
  protected readonly live = httpResource<DistrictMapDto>(() => '/api/games/districts');
  protected readonly myNickname = computed(() => this.live.hasValue() ? this.live.value().myNickname : null);
  private readonly nicknameModel = signal({ nickname: '' });
  protected readonly nicknameForm = form(this.nicknameModel, (path) => {
    required(path.nickname, { message: 'Unesite nadimak.' });
    minLength(path.nickname, 2, { message: 'Nadimak mora imati najmanje 2 znaka.' });
    maxLength(path.nickname, 24, { message: 'Nadimak može imati najviše 24 znaka.' });
  });
  protected readonly editingNickname = signal(false);
  protected readonly savingNickname = signal(false);
  protected readonly nicknameNotice = signal<string | null>(null);
  protected readonly nicknameError = signal<string | null>(null);
  protected readonly historyDays = computed(() => this.live.hasValue() ? this.live.value().historyDays : 0);
  protected readonly timeline = form(signal({ daysAgo: 0 }), (path) => {
    min(path.daysAgo, 0);
    max(path.daysAgo, () => this.historyDays());
  });
  protected readonly selectedDay = computed(() => {
    if (!this.live.hasValue()) {
      return null;
    }
    return this.dayBefore(this.live.value().today, this.timeline.daysAgo().value());
  });
  protected readonly earliestDay = computed(() => this.live.hasValue()
    ? this.dayBefore(this.live.value().today, this.historyDays())
    : null);
  protected readonly timelineFill = computed(() => {
    const length = this.historyDays();
    return length === 0 ? 100 : 100 * (length - this.timeline.daysAgo().value()) / length;
  });
  protected readonly timelineLabel = computed(() => {
    const day = this.selectedDay();
    return this.historicalView() && day ? formatDate(day + 'T12:00:00') : 'Danas';
  });
  protected readonly historical = httpResource<DistrictMapDto>(() => {
    const day = this.selectedDay();
    return day && Number(this.timeline.daysAgo().value()) > 0
      ? `/api/games/districts?day=${day}`
      : undefined;
  });
  protected readonly districts = computed(() => {
    if (Number(this.timeline.daysAgo().value()) === 0) {
      return this.live.hasValue() ? this.live.value().districts : [];
    }
    return this.historical.hasValue() ? this.historical.value().districts : [];
  });
  private readonly fitRequest = signal(0);
  protected readonly mapFitKey = computed(() => this.fitRequest().toString());
  protected readonly mapBounds = signal<MapBounds>(SerbiaBounds);
  protected readonly polygons = computed<MapPolygon[]>(() => this.showNeighbourhoods()
    ? [
        ...this.cityPolygons,
        ...this.districts().map((district): MapPolygon => ({
          id: district.id,
          points: district.boundary,
          tone: district.status,
        })),
      ]
    : this.countryPolygons);

  protected readonly selected = signal<string | null>(null);
  private readonly selectedAreaId = signal<string | null>(null);
  protected readonly selectedArea = computed(() =>
    (this.grbavica.id === this.selectedAreaId() ? this.grbavica : undefined) ??
    serbiaCityAreas.find((area) => area.id === this.selectedAreaId()) ??
    serbiaAreas.find((area) => area.id === this.selectedAreaId()),
  );
  protected readonly selectedPolygon = computed(() => this.selected() ?? this.selectedAreaId());
  protected readonly selectedStatus = computed(() =>
    this.districts().find((item) => item.id === this.selected())?.status,
  );
  protected readonly weekly = signal(false);
  protected readonly page = signal(1);
  protected readonly pageSize = 10;
  protected readonly details = httpResource<DistrictDetailsDto>(() => {
    const id = this.selected();
    return id && !this.historicalView()
      ? `/api/games/districts/${id}?weekly=${this.weekly()}&page=${this.page()}&pageSize=${this.pageSize}`
      : undefined;
  });

  protected readonly historicalView = computed(() => Number(this.timeline.daysAgo().value()) > 0);
  protected readonly date = formatDate;
  protected readonly number = formatNumber;
  protected readonly labels: Record<DistrictStatus, { label: string; badge: string }> = {
    owned: { label: 'Osvojen', badge: 'badge badge--success' },
    other: { label: 'Tuđi kvart', badge: 'badge district-status--other' },
    unowned: { label: 'Neosvojen', badge: 'badge badge--muted' },
    atRisk: { label: 'Ugrožen', badge: 'badge district-status--at-risk' },
  };

  private dayBefore(today: string, days: number): string {
    const date = new Date(`${today}T12:00:00Z`);
    date.setUTCDate(date.getUTCDate() - days);
    return date.toISOString().slice(0, 10);
  }

  protected editNickname(): void {
    this.nicknameForm().reset({ nickname: this.myNickname() ?? '' });
    this.nicknameNotice.set(null);
    this.nicknameError.set(null);
    this.editingNickname.set(true);
  }

  protected async saveNickname(event: Event): Promise<void> {
    event.preventDefault();
    if (this.savingNickname()) {
      return;
    }

    this.nicknameError.set(null);
    const nickname = this.nicknameModel().nickname.trim();
    this.nicknameForm.nickname().value.set(nickname);
    if (this.nicknameForm().invalid()) {
      this.nicknameForm().markAsTouched();
      return;
    }

    this.savingNickname.set(true);
    try {
      await this.browsing.setNickname({ nickname });
      this.editingNickname.set(false);
      this.nicknameNotice.set('Nadimak je sačuvan.');
      this.live.reload();
      this.historical.reload();
      this.details.reload();
    } catch (error: unknown) {
      this.nicknameError.set(serverMessage(error, 'Nadimak nije sačuvan. Pokušajte ponovo.'));
    } finally {
      this.savingNickname.set(false);
    }
  }

  protected select(id: string): void {
    if (id === this.grbavica.id || serbiaCityAreas.some((area) => area.id === id) ||
        serbiaAreas.some((area) => area.id === id)) {
      this.selected.set(null);
      this.selectedAreaId.set(id);
      return;
    }

    this.selectedAreaId.set(null);
    this.page.set(1);
    this.selected.set(id);
    const district = this.districts().find((item) => item.id === id);
    if (!this.showNeighbourhoods() && district !== undefined) {
      const latitudes = district.boundary.map((point) => point.latitude);
      const longitudes = district.boundary.map((point) => point.longitude);
      this.mapBounds.set({
        south: Math.min(...latitudes), north: Math.max(...latitudes),
        west: Math.min(...longitudes), east: Math.max(...longitudes),
      });
      this.fitRequest.update((request) => request + 1);
    }
  }

  protected setRanking(weekly: boolean): void {
    this.page.set(1);
    this.weekly.set(weekly);
  }

  protected movePage(step: number): void {
    this.page.update((value) => value + step);
  }

  protected challengeLink(id: string, kind: DistrictChallengeKind): string[] {
    switch (kind) {
      case 'quiz': return ['/games/quizzes', id, 'map'];
      case 'location': return ['/games/location-challenges', id, 'play'];
      case 'social': return ['/games/social-challenges', id];
    }
  }

  protected totalPages(totalCount: number): number {
    return Math.ceil(totalCount / this.pageSize);
  }

  protected time(iso: string): string {
    const seconds = String(new Date(iso).getSeconds()).padStart(2, '0');
    return `${formatDateTime(iso)}:${seconds}`;
  }
}
