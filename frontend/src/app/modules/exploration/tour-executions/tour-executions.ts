import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BarRefresh } from '../../../shared/bar/bar-refresh';
import {
  CheckPositionDto,
  FindDetailDto,
  PlanChangeDto,
  PositionCheckResultDto,
  RecordListeningDto,
  ReplanningResultDto,
  ReportClosedDto,
  UnlockStoryDto,
} from '../api/exploration-api-types';

const EXECUTIONS_URL = '/api/exploration/tour-executions';
const ACTIVE_URL = `${EXECUTIONS_URL}/active`;

@Injectable({ providedIn: 'root' })
export class TourExecutions {
  private readonly http = inject(HttpClient);
  private readonly barRefresh = inject(BarRefresh);

  // The server decides whether the tourist reached the next key point and returns only the
  // outcome; the page reads the rest through its queries.
  async checkPosition(dto: CheckPositionDto): Promise<PositionCheckResultDto> {
    const result = await firstValueFrom(
      this.http.post<PositionCheckResultDto>(`${ACTIVE_URL}/position-checks`, dto),
    );
    // The bar shows the tour in progress and its reached key points.
    if (result.outcome !== 'NotNear') {
      this.barRefresh.refresh();
    }
    return result;
  }

  // The next place of the plan is closed. The server changes the rest of the plan and returns only
  // whether the tour goes on; the page reads the new plan through its queries.
  async reportClosed(dto: ReportClosedDto): Promise<ReplanningResultDto> {
    const result = await firstValueFrom(
      this.http.post<ReplanningResultDto>(`${ACTIVE_URL}/closed-places`, dto),
    );
    this.barRefresh.refresh();
    return result;
  }

  async acceptPlanChange(dto: PlanChangeDto): Promise<ReplanningResultDto> {
    const result = await firstValueFrom(
      this.http.post<ReplanningResultDto>(`${ACTIVE_URL}/accepted-plan-changes`, dto),
    );
    this.barRefresh.refresh();
    return result;
  }

  // The plan stays, and the server does not warn about the same changes again.
  async keepPlan(dto: PlanChangeDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${ACTIVE_URL}/declined-plan-changes`, dto));
  }

  // The tourist has at most one tour in progress, so the server needs nothing but the tourist.
  async abandon(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${ACTIVE_URL}/abandonment`, {}));
  }

  // The tourist goes on with an abandoned session, which becomes their tour in progress again; the
  // server decides whether it still can be resumed.
  async resume(executionId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${EXECUTIONS_URL}/${executionId}/resumption`, {}));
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

  // The tourist states that they found a detail of a reached key point; the server then reveals
  // its story through the page's queries.
  async findDetail(executionId: string, dto: FindDetailDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${EXECUTIONS_URL}/${executionId}/found-details`, dto),
    );
  }

  // The tourist asks to unlock the story of a reached key point; the server asks Games whether
  // its challenge is solved and reveals the story through the page's queries.
  async unlockStory(executionId: string, dto: UnlockStoryDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${EXECUTIONS_URL}/${executionId}/unlocked-key-points`, dto),
    );
  }
}
