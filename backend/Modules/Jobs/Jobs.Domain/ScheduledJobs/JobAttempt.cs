namespace Jobs.Domain.ScheduledJobs;

// One run of a job: when it started and, if it failed, why.
public sealed record JobAttempt
{
    public DateTime StartedAt { get; private init; }
    public string? Error { get; private init; }

    private JobAttempt() { }

    public JobAttempt(DateTime startedAt, string? error)
    {
        StartedAt = startedAt;
        Error = error;
    }

    public JobAttempt FailedWith(string error) => new(StartedAt, error);
}
