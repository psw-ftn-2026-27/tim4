import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

// The command of the jobs page: run a failed job again.
// The page reads the jobs itself, with an httpResource of /api/jobs.
@Injectable({ providedIn: 'root' })
export class JobMonitoringService {
  private readonly http = inject(HttpClient);

  async retry(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/jobs/${id}/retry`, null));
  }
}
