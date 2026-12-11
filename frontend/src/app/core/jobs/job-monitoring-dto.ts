// Mirrors Jobs.Application.JobMonitoring on the server, one to one.

export type ScheduledJobStatus = 'Scheduled' | 'Running' | 'Succeeded' | 'Failed' | 'Cancelled';

export interface JobAttemptDto {
  startedAt: string;
  error: string | null;
}

export interface MonitoredJobDto {
  id: string;
  module: string;
  kind: string;
  runAt: string;
  status: ScheduledJobStatus;
  attemptCount: number;
  attempts: JobAttemptDto[];
}
