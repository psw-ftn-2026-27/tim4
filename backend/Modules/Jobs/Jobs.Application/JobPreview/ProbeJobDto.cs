using Jobs.Domain.ScheduledJobs;

namespace Jobs.Application.JobPreview;

// ExecutedAt is when the successful attempt started, and null for a job that has not succeeded.
public sealed record ProbeJobDto(
    string Key, ScheduledJobStatus Status, DateTime RunAt, int AttemptCount, string? LastError, DateTime? ExecutedAt);
