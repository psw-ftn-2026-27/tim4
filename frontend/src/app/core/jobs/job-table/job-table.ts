import { Component, input, output, signal } from '@angular/core';
import { formatDateTime } from '../../../shared/util/format';
import { MonitoredJobDto, ScheduledJobStatus } from '../job-monitoring-dto';

export const STATUS_LABELS: Record<ScheduledJobStatus, { label: string; badge: string }> = {
  Scheduled: { label: '◷ Zakazan', badge: 'badge badge--draft' },
  Running: { label: '▶ U toku', badge: 'badge badge--published' },
  Succeeded: { label: '✓ Izvršen', badge: 'badge badge--success' },
  Cancelled: { label: '✕ Otkazan', badge: 'badge badge--muted' },
  Failed: { label: '✕ Neuspešan', badge: 'badge badge--failed' },
};

// A failed retry shows in the row of its job.
export interface JobRowError {
  id: string;
  message: string;
}

// The jobs of every module, one row each. A failed job has "Greške", which opens the list of its
// attempts under the row, and "Pokreni ponovo"; any other job leaves both cells empty.
@Component({
  selector: 'app-job-table',
  styleUrl: './job-table.scss',
  templateUrl: './job-table.html',
})
export class JobTable {
  readonly jobs = input.required<MonitoredJobDto[]>();
  readonly pending = input(false);
  readonly rowError = input<JobRowError | null>(null);

  readonly retry = output<string>();

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly formatDateTime = formatDateTime;

  // The job whose attempts are open under its row; one at a time.
  protected readonly expandedId = signal<string | null>(null);

  protected toggle(id: string): void {
    this.expandedId.update((current) => (current === id ? null : id));
  }
}
