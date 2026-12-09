using Jobs.Domain.ScheduledJobs;

namespace Jobs.Application.JobMonitoring;

// A null status means jobs in any state.
public sealed record JobSearchDto(ScheduledJobStatus? Status);
