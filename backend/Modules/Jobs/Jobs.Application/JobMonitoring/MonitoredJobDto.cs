using Jobs.Domain.ScheduledJobs;

namespace Jobs.Application.JobMonitoring;

// Attempts are in the order they were made.
public sealed record MonitoredJobDto(
    Guid Id, string Module, string Kind, DateTime RunAt, ScheduledJobStatus Status, int AttemptCount,
    List<JobAttemptDto> Attempts);
