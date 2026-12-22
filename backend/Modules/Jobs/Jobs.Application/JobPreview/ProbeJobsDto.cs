namespace Jobs.Application.JobPreview;

public sealed record ProbeJobsDto(List<ProbeJobDto> Jobs, DateTime? LastRecurringRunAt);
