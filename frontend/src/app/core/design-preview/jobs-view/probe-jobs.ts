import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { RescheduleProbeJobDto, ScheduleProbeJobDto } from './probe-jobs-dto';

const BASE_URL = '/api/jobs/preview';

// The commands of the probe jobs page: schedule, move and cancel a probe job.
// The page reads the jobs itself, with an httpResource of /api/jobs/preview.
@Injectable({ providedIn: 'root' })
export class ProbeJobs {
  private readonly http = inject(HttpClient);

  async schedule(dto: ScheduleProbeJobDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
  }

  async reschedule(key: string, dto: RescheduleProbeJobDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${key}`, dto));
  }

  async cancel(key: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${key}/cancel`, null));
  }
}
