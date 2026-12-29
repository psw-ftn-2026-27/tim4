import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDate, formatKm, formatMinutes } from '../../../../shared/util/format';
import { ExecutionHistoryDto } from '../../api/exploration-api-types';
import { executionStatusBadges, executionStatusLabels } from '../journey-review/journey-review';

// A rejected resumption, shown in the row of its session.
export interface ResumeError {
  executionId: string;
  message: string;
}

// The statistics over all of the tourist's sessions and the table of those sessions, the latest first.
@Component({
  imports: [RouterLink],
  selector: 'app-journey-history',
  styleUrl: './journey-history.scss',
  templateUrl: './journey-history.html',
})
export class JourneyHistory {
  readonly history = input.required<ExecutionHistoryDto>();
  // True while a resumption is being sent, so no other one can start.
  readonly pending = input(false);
  readonly resumeError = input<ResumeError | null>(null);

  // The ID of the abandoned session the tourist wants to go on with.
  readonly resumed = output<string>();

  protected readonly statusBadges = executionStatusBadges;
  protected readonly statusLabels = executionStatusLabels;

  protected readonly formatDate = formatDate;
  protected readonly formatKm = formatKm;
  protected readonly formatMinutes = formatMinutes;
}
