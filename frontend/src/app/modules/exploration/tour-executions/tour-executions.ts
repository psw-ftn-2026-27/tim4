import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CheckPositionDto,
  PositionCheckResultDto,
  RecordListeningDto,
} from '../api/exploration-api-types';

const ACTIVE_URL = '/api/exploration/tour-executions/active';

@Injectable({ providedIn: 'root' })
export class TourExecutions {
  private readonly http = inject(HttpClient);

  // The server decides whether the tourist reached the next key point and returns only the
  // outcome; the page reads the rest through its queries.
  async checkPosition(dto: CheckPositionDto): Promise<PositionCheckResultDto> {
    return await firstValueFrom(
      this.http.post<PositionCheckResultDto>(`${ACTIVE_URL}/position-checks`, dto),
    );
  }

  // The tourist has at most one tour in progress, so the server needs nothing but the tourist.
  async abandon(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${ACTIVE_URL}/abandonment`, {}));
  }

  // One report per playback of a key point's story: how many seconds of it the tourist heard.
  // The server decides whether that counts as heard to the end and whether it is a replay.
  async recordListening(executionId: string, dto: RecordListeningDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `/api/exploration/tour-executions/${executionId}/narration-listenings`,
        dto,
      ),
    );
  }
}
