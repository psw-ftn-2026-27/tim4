namespace Jobs.Application.JobMonitoring;

// Error is null for an attempt that succeeded or is still running.
public sealed record JobAttemptDto(DateTime StartedAt, string? Error);
