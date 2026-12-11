using Jobs.Application.ScheduledJobs;
using Shared.Domain.Exceptions;

namespace Jobs.Application.JobMonitoring;

// The administrator's manual retry picks a job by its ID, because the administrator sees the jobs of
// every module and does not act on behalf of one of them.
public sealed class JobMonitoringService
{
    private readonly IScheduledJobRepository _jobRepository;
    private readonly IUnitOfWork _unitOfWork;

    public JobMonitoringService(IScheduledJobRepository jobRepository, IUnitOfWork unitOfWork)
    {
        _jobRepository = jobRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task RetryJobAsync(Guid jobId)
    {
        var job = await _jobRepository.GetAsync(jobId)
            ?? throw new NotFoundException("Posao nije pronađen.");

        job.Retry(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
