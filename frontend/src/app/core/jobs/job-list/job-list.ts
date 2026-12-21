import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { PageResult } from '../../../shared/api/page-result';
import { serverMessage } from '../../../shared/util/server-message';
import { JobMonitoringService } from '../job-monitoring';
import { MonitoredJobDto, ScheduledJobStatus } from '../job-monitoring-dto';
import { JobRowError, JobTable } from '../job-table/job-table';

const PAGE_SIZE = 20;

// "Svi" sends no state, so the server returns jobs in every state.
const FILTERS: { label: string; status: ScheduledJobStatus | null }[] = [
  { label: 'Svi', status: null },
  { label: 'Zakazani', status: 'Scheduled' },
  { label: 'Izvršeni', status: 'Succeeded' },
  { label: 'Neuspešni', status: 'Failed' },
];

// The administrator's view of the jobs of every module (Jobs): a chip narrows the table to one
// state, a failed job shows the error of each attempt and can be run again. The page does not
// change by itself when a job runs on the server; "Osveži" reads the jobs again.
@Component({
  imports: [JobTable],
  selector: 'app-job-list',
  styleUrl: './job-list.scss',
  templateUrl: './job-list.html',
})
export class JobList {
  private readonly commands = inject(JobMonitoringService);

  protected readonly filters = FILTERS;
  protected readonly status = signal<ScheduledJobStatus | null>(null);
  protected readonly page = signal(1);

  protected readonly jobs = httpResource<PageResult<MonitoredJobDto>>(() => {
    const status = this.status();
    const filter = status === null ? '' : `status=${status}&`;
    return `/api/jobs?${filter}page=${this.page()}&pageSize=${PAGE_SIZE}`;
  });

  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil((this.jobs.value()?.totalCount ?? 0) / PAGE_SIZE)),
  );

  protected readonly pending = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly rowError = signal<JobRowError | null>(null);

  protected selectStatus(status: ScheduledJobStatus | null): void {
    this.status.set(status);
    this.page.set(1);
    this.rowError.set(null);
  }

  protected changePage(change: number): void {
    const page = this.page() + change;
    if (page >= 1 && page <= this.pageCount()) {
      this.page.set(page);
      this.rowError.set(null);
    }
  }

  protected refresh(): void {
    this.notice.set(null);
    this.rowError.set(null);
    this.jobs.reload();
  }

  protected async retry(id: string): Promise<void> {
    if (this.pending()) return;
    this.pending.set(true);
    this.rowError.set(null);
    this.notice.set(null);
    try {
      await this.commands.retry(id);
      this.notice.set('Posao je ponovo zakazan.');
      this.jobs.reload();
    } catch (failure) {
      this.rowError.set({ id, message: serverMessage(failure, 'Posao nije ponovo zakazan.') });
    } finally {
      this.pending.set(false);
    }
  }
}
