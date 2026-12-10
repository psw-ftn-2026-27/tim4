using System.Text.Json;
using Jobs.Contracts;

namespace Jobs.Application.JobPreview;

// The preview page schedules its probe jobs through IJobScheduler, the same way any module does.
public sealed class JobPreviewService
{
    private readonly IJobScheduler _jobScheduler;

    public JobPreviewService(IJobScheduler jobScheduler)
    {
        _jobScheduler = jobScheduler;
    }

    public Task ScheduleProbeJobAsync(ScheduleProbeJobDto dto)
    {
        var payload = JsonSerializer.Serialize(new ProbePayload(dto.ShouldFail), JsonSerializerOptions.Web);
        return _jobScheduler.ScheduleAsync(ProbeJobHandler.ProbeKind, Guid.NewGuid().ToString(), payload, dto.RunAt);
    }

    public Task RescheduleProbeJobAsync(string key, RescheduleProbeJobDto dto)
    {
        return _jobScheduler.RescheduleAsync(ProbeJobHandler.ProbeKind, key, dto.RunAt);
    }

    public Task CancelProbeJobAsync(string key)
    {
        return _jobScheduler.CancelAsync(ProbeJobHandler.ProbeKind, key);
    }
}
