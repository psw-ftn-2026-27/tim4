import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { StartTourDto } from '../api/exploration-api-types';

@Injectable({ providedIn: 'root' })
export class TourPlanning {
  private readonly http = inject(HttpClient);

  // The plan page starts the tour, so the command lives in this group's service even though the
  // server serves it from the TourExecutions group.
  async startTour(dto: StartTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/exploration/tour-executions', dto));
  }
}
