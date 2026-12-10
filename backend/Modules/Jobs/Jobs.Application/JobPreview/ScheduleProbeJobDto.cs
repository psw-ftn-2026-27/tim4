namespace Jobs.Application.JobPreview;

public sealed record ScheduleProbeJobDto(DateTime RunAt, bool ShouldFail);
