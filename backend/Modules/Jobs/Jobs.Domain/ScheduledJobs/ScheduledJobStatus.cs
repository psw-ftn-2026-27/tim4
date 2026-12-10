namespace Jobs.Domain.ScheduledJobs;

public enum ScheduledJobStatus
{
    Scheduled,
    Running,
    Succeeded,
    Failed,
    Cancelled
}
