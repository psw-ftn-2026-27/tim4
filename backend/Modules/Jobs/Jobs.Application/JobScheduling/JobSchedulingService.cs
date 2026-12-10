using Jobs.Application.ScheduledJobs;
using Jobs.Contracts;
using Jobs.Domain.ScheduledJobs;
using Shared.Domain.Exceptions;

namespace Jobs.Application.JobScheduling;

// The contract other modules use to schedule, move and cancel their jobs.
public sealed class JobSchedulingService : IJobScheduler
{
    private readonly IScheduledJobRepository _jobRepository;
    private readonly IUnitOfWork _unitOfWork;

    public JobSchedulingService(IScheduledJobRepository jobRepository, IUnitOfWork unitOfWork)
    {
        _jobRepository = jobRepository;
        _unitOfWork = unitOfWork;
    }

    // A second scheduled job with the same kind and key is refused by a unique index on save.
    public async Task ScheduleAsync(string kind, string key, string payload, DateTime runAt)
    {
        _jobRepository.Add(new ScheduledJob(kind, key, payload, runAt));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RescheduleAsync(string kind, string key, DateTime runAt)
    {
        var job = await GetJobAsync(kind, key);

        job.Reschedule(runAt);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CancelAsync(string kind, string key)
    {
        var job = await GetJobAsync(kind, key);

        job.Cancel();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<ScheduledJob> GetJobAsync(string kind, string key)
    {
        return await _jobRepository.GetByKindAndKeyAsync(kind, key)
            ?? throw new NotFoundException("Posao nije pronađen.");
    }
}
