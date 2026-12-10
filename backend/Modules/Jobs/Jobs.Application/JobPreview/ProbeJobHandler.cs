using System.Text.Json;
using Jobs.Contracts;

namespace Jobs.Application.JobPreview;

// The probe job of the platform's preview page. It changes nothing, so it is safe to repeat;
// it throws when it was scheduled with the choice to fail.
public sealed class ProbeJobHandler : IJobHandler
{
    public const string ProbeKind = "jobs.probe";

    public string Kind => ProbeKind;

    public Task RunAsync(string key, string payload)
    {
        var probe = JsonSerializer.Deserialize<ProbePayload>(payload, JsonSerializerOptions.Web)!;
        if (probe.ShouldFail)
        {
            throw new InvalidOperationException("Probni posao je zakazan tako da ne uspe.");
        }
        return Task.CompletedTask;
    }
}
