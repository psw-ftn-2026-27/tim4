import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { formatDateTime } from '../../../shared/util/format';
import { serverMessage } from '../../../shared/util/server-message';
import { ProbeJobs } from './probe-jobs';
import { ProbeJobsDto, ScheduledJobStatus } from './probe-jobs-dto';

export const STATUS_LABELS: Record<ScheduledJobStatus, { label: string; badge: string }> = {
  Scheduled: { label: '◷ Zakazan', badge: 'badge badge--draft' },
  Running: { label: '▶ U toku', badge: 'badge badge--published' },
  Succeeded: { label: '✓ Izvršen', badge: 'badge badge--success' },
  Cancelled: { label: '✕ Otkazan', badge: 'badge badge--muted' },
  Failed: { label: '✕ Neuspešan', badge: 'badge badge--failed' },
};

interface ScheduleForm {
  runAt: string;
  shouldFail: boolean;
}

const EMPTY_SCHEDULE: ScheduleForm = { runAt: '', shouldFail: false };

// A date-and-time field holds local time without a zone ("2026-12-08T14:05"); the server gets
// the same moment in UTC, with "Z".
function toUtc(local: string): string {
  return new Date(local).toISOString();
}

// The probe page of scheduled jobs (Jobs): schedules, moves and cancels probe jobs through the
// same scheduler every module uses, and shows how each one ended. The page does not change by
// itself when a job runs on the server; "Osveži" reads the jobs again.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-jobs-view',
  styleUrl: './jobs-view.scss',
  templateUrl: './jobs-view.html',
})
export class JobsView {
  private readonly probeJobs = inject(ProbeJobs);

  protected readonly jobs = httpResource<ProbeJobsDto>(() => '/api/jobs/preview');

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly formatDateTime = formatDateTime;

  protected readonly scheduleForm = form(signal<ScheduleForm>({ ...EMPTY_SCHEDULE }), (path) => {
    required(path.runAt, { message: 'Unesite trenutak izvršavanja.' });
  });

  // The new moment of the job being moved; one row moves at a time.
  protected readonly moveForm = form(signal({ runAt: '' }), (path) => {
    required(path.runAt, { message: 'Unesite nov trenutak.' });
  });

  protected readonly pending = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly scheduleError = signal<string | null>(null);
  // A failed move or cancel shows in the row of its job.
  protected readonly rowError = signal<{ key: string; message: string } | null>(null);
  // The job whose row shows the move field, and the one whose cancel waits for confirmation.
  protected readonly moving = signal<string | null>(null);
  protected readonly cancelling = signal<string | null>(null);

  protected refresh(): void {
    this.notice.set(null);
    this.jobs.reload();
  }

  protected async schedule(event: Event): Promise<void> {
    event.preventDefault();
    if (this.pending()) return;
    if (!this.scheduleForm().valid()) {
      this.scheduleForm().markAsTouched();
      return;
    }
    this.pending.set(true);
    this.scheduleError.set(null);
    this.notice.set(null);
    try {
      await this.probeJobs.schedule({
        runAt: toUtc(this.scheduleForm.runAt().value()),
        shouldFail: this.scheduleForm.shouldFail().value(),
      });
      this.scheduleForm().reset({ ...EMPTY_SCHEDULE });
      this.notice.set('Probni posao je zakazan.');
      this.jobs.reload();
    } catch (failure) {
      this.scheduleError.set(serverMessage(failure, 'Probni posao nije zakazan.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected openMove(key: string): void {
    this.moveForm().reset({ runAt: '' });
    this.moving.set(key);
    this.cancelling.set(null);
    this.rowError.set(null);
  }

  protected openCancel(key: string): void {
    this.cancelling.set(key);
    this.moving.set(null);
    this.rowError.set(null);
  }

  protected async move(event: Event, key: string): Promise<void> {
    event.preventDefault();
    if (this.pending()) return;
    if (!this.moveForm().valid()) {
      this.moveForm().markAsTouched();
      return;
    }
    this.pending.set(true);
    this.rowError.set(null);
    this.notice.set(null);
    try {
      await this.probeJobs.reschedule(key, { runAt: toUtc(this.moveForm.runAt().value()) });
      this.moving.set(null);
      this.notice.set('Probni posao je pomeren.');
      this.jobs.reload();
    } catch (failure) {
      this.rowError.set({ key, message: serverMessage(failure, 'Probni posao nije pomeren.') });
    } finally {
      this.pending.set(false);
    }
  }

  protected async cancel(key: string): Promise<void> {
    if (this.pending()) return;
    this.pending.set(true);
    this.rowError.set(null);
    this.notice.set(null);
    try {
      await this.probeJobs.cancel(key);
      this.cancelling.set(null);
      this.notice.set('Probni posao je otkazan.');
      this.jobs.reload();
    } catch (failure) {
      this.rowError.set({ key, message: serverMessage(failure, 'Probni posao nije otkazan.') });
    } finally {
      this.pending.set(false);
    }
  }
}
