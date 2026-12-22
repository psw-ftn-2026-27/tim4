using Jobs.Contracts;

namespace Jobs.Application.JobPreview;

// The probe recurring job of the platform's preview page: runs every minute and does nothing.
public sealed class ProbeRecurringJobHandler : IRecurringJobHandler
{
    public const string ProbeKind = "jobs.probe-recurring";

    public string Kind => ProbeKind;

    public TimeSpan Interval => TimeSpan.FromMinutes(1);

    public Task RunAsync(string key, string payload)
    {
        return Task.CompletedTask;
    }
}
