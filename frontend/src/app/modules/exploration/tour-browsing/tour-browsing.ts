import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BarRefresh } from '../../../shared/bar/bar-refresh';
import {
  RecordLocationSearchDto,
  StartTourDto,
  TourSort,
  TransportMode,
} from '../api/exploration-api-types';
import { ChosenDeparture } from '../tour-planning/plan-form/plan-form';

const BASE_URL = '/api/exploration/location-searches';
const TOUR_EXECUTIONS_URL = '/api/exploration/tour-executions';

export const EMPTY_FILTERS = {
  name: '',
  tags: '',
  easy: false,
  moderate: false,
  hard: false,
  transport: '' as TransportMode | '',
  priceTo: null as number | null,
  lengthTo: null as number | null,
  onlyDiscounted: false,
  sort: '' as TourSort | '',
};

// The circle the server searches in, made from the part of the map the tourist chose.
export interface SearchArea {
  latitude: number;
  longitude: number;
  radiusInKm: number;
}

@Injectable({ providedIn: 'root' })
export class TourBrowsing {
  private readonly http = inject(HttpClient);
  private readonly barRefresh = inject(BarRefresh);

  // The search of the tour list. It lives here and not in the page, so the tourist who opens a
  // tour and comes back finds the same search. It belongs to one user.
  private searchUserId: string | null = null;
  readonly filters = signal({ ...EMPTY_FILTERS });
  // The text fields as of the last Enter, so typing does not reload the list on every key.
  readonly appliedText = signal({ name: '', tags: '' });
  // The departure from the last "Primeni"; its way of travel replaces every other one.
  readonly departure = signal<ChosenDeparture | null>(null);
  // 'auto' follows the preference's own "open the search with my preferences" choice until the
  // tourist turns the chip on or off.
  readonly preferenceMode = signal<'auto' | 'on' | 'off'>('auto');
  readonly area = signal<SearchArea | null>(null);
  // A page belongs to one set of criteria; new criteria start again at page 1.
  readonly pageState = signal({ key: '', page: 1 });

  // Called when the tour list opens. The service outlives a sign-out, so another user in the same
  // tab must not find the search of the previous one.
  openSearchFor(userId: string | null): void {
    if (userId === this.searchUserId) {
      return;
    }
    this.searchUserId = userId;
    this.filters.set({ ...EMPTY_FILTERS });
    this.appliedText.set({ name: '', tags: '' });
    this.departure.set(null);
    this.preferenceMode.set('auto');
    this.area.set(null);
    this.pageState.set({ key: '', page: 1 });
  }

  async recordLocationSearch(dto: RecordLocationSearchDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
  }

  // Payment checks the cart rules; a rejection arrives as its ProblemDetails.
  async addToCart(tourId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/exploration/tours/${tourId}/cart`, {}));
    // The cart count in the bar changes while the tourist stays on the tour's page.
    this.barRefresh.refresh();
  }

  // The tour details page starts the tour, so the command lives in this group's service even
  // though the server serves it from the TourExecutions group.
  async startTour(dto: StartTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(TOUR_EXECUTIONS_URL, dto));
  }
}
