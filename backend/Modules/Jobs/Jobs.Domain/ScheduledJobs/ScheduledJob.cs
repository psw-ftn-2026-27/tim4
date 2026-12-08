using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Jobs.Domain.ScheduledJobs;

// A one-time job a module asked for: run the code of Kind with Key and Payload at RunAt.
// Times are UTC, and the current moment is always passed in.
public sealed class ScheduledJob : AggregateRoot
{
    public const int MaxAttempts = 3;

    private readonly List<JobAttempt> _attempts = [];

    public string Kind { get; private set; }
    public string Key { get; private set; }
    public string Payload { get; private set; }
    public DateTime RunAt { get; private set; }
    public ScheduledJobStatus Status { get; private set; }
    // In the order they were made; the last one is the current or most recent run.
    public IReadOnlyList<JobAttempt> Attempts => _attempts;

    private ScheduledJob()
    {
        Kind = null!;
        Key = null!;
        Payload = null!;
    }

    public ScheduledJob(string kind, string key, string payload, DateTime runAt)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(kind))
        {
            throw new DomainException("Posao mora imati vrstu.");
        }
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new DomainException("Posao mora imati oznaku.");
        }

        Kind = kind;
        Key = key;
        Payload = payload;
        RunAt = runAt;
        Status = ScheduledJobStatus.Scheduled;
    }

    // A moment in the past is allowed: the job then runs as soon as possible.
    public void Reschedule(DateTime runAt)
    {
        EnsureScheduled("Pomeriti se može samo zakazan posao.");

        RunAt = runAt;
    }

    public void Cancel()
    {
        EnsureScheduled("Otkazati se može samo zakazan posao.");

        Status = ScheduledJobStatus.Cancelled;
    }

    // Only a scheduled job starts, so a finished job never runs again and a running one never
    // runs twice at the same time. A job whose moment has passed starts right away.
    public void Start(DateTime now)
    {
        EnsureScheduled("Pokrenuti se može samo zakazan posao.");
        if (RunAt > now)
        {
            throw new DomainException("Trenutak izvršavanja posla još nije došao.");
        }

        Status = ScheduledJobStatus.Running;
        _attempts.Add(new JobAttempt(now, null));
    }

    public void Succeed()
    {
        EnsureRunning();

        Status = ScheduledJobStatus.Succeeded;
    }

    // RunAt stays the same, so a job that failed fewer than MaxAttempts times is due again at once.
    public void Fail(string error)
    {
        EnsureRunning();

        _attempts[^1] = _attempts[^1].FailedWith(error);
        Status = _attempts.Count >= MaxAttempts ? ScheduledJobStatus.Failed : ScheduledJobStatus.Scheduled;
    }

    // A retried job keeps its attempts, so it gets one more run; failing again makes it failed again.
    public void Retry()
    {
        if (Status != ScheduledJobStatus.Failed)
        {
            throw new DomainException("Ponovo se može zakazati samo neuspešan posao.");
        }

        Status = ScheduledJobStatus.Scheduled;
    }

    private void EnsureScheduled(string message)
    {
        if (Status != ScheduledJobStatus.Scheduled)
        {
            throw new DomainException(message);
        }
    }

    private void EnsureRunning()
    {
        if (Status != ScheduledJobStatus.Running)
        {
            throw new DomainException("Ishod se beleži samo za posao koji je u toku.");
        }
    }
}
