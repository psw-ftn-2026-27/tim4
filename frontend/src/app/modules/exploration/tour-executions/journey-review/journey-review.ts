import { httpResource } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ReachedKeyPointDetailDto,
  TourExecutionDto,
  TourExecutionStatus,
} from '../../api/exploration-api-types';
import { DetailPicture } from '../detail-picture/detail-picture';
import { TourExecutions } from '../tour-executions';

export const executionStatusBadges: Record<TourExecutionStatus, string> = {
  InProgress: 'badge badge--published',
  Completed: 'badge badge--success',
  Abandoned: 'badge badge--muted',
};

export const executionStatusLabels: Record<TourExecutionStatus, string> = {
  InProgress: '▶ U toku',
  Completed: '✓ Završena',
  Abandoned: '⊘ Napuštena',
};

// One of the tourist's sessions, opened from "Moja putovanja": the key points it reached, each
// with its image and details, where the tourist confirms the details still left to find.
@Component({
  imports: [DetailPicture, RouterLink],
  selector: 'app-journey-review',
  styleUrl: './journey-review.scss',
  templateUrl: './journey-review.html',
})
export class JourneyReview {
  private readonly tourExecutions = inject(TourExecutions);

  // The session ID from the route journeys/:executionId.
  readonly executionId = input.required<string>();

  protected readonly execution = httpResource<TourExecutionDto>(
    () => `/api/exploration/tour-executions/${this.executionId()}`,
  );

  protected readonly pending = signal(false);
  // A rejected confirmation of a detail, shown above the image of its key point.
  protected readonly findError = signal<{ keyPointId: string; message: string } | null>(null);

  protected readonly statusBadges = executionStatusBadges;
  protected readonly statusLabels = executionStatusLabels;

  // The tourist confirms a detail of a reached key point; the reloaded session shows its story.
  protected async findDetail(keyPointId: string, detail: ReachedKeyPointDetailDto): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.findError.set(null);
    try {
      await this.tourExecutions.findDetail(this.executionId(), { keyPointId, detailId: detail.id });
      this.execution.reload();
    } catch (failure) {
      this.findError.set({
        keyPointId,
        message: serverMessage(failure, 'Detalj nije moguće potvrditi.'),
      });
    } finally {
      this.pending.set(false);
    }
  }
}
