// Mirrors Jobs.Application.JobPreview on the server, one to one.

export type ScheduledJobStatus = 'Scheduled' | 'Running' | 'Succeeded' | 'Failed' | 'Cancelled';

export interface ProbeJobDto {
  key: string;
  status: ScheduledJobStatus;
  runAt: string;
  attemptCount: number;
  lastError: string | null;
  executedAt: string | null;
}

export interface ProbeJobsDto {
  jobs: ProbeJobDto[];
  lastRecurringRunAt: string | null;
}

export interface ScheduleProbeJobDto {
  runAt: string;
  shouldFail: boolean;
}

export interface RescheduleProbeJobDto {
  runAt: string;
}
