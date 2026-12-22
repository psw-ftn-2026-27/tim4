using System.Globalization;
using Jobs.Application.RecurringJobs;
using Jobs.Application.ScheduledJobs;
using Jobs.Contracts;
using Jobs.Domain.ScheduledJobs;
using Shared.Domain.Exceptions;

namespace Jobs.Application.JobExecution;

// Called by the background worker; no module calls it.
public sealed class JobExecutionService
{
    private readonly IScheduledJobRepository _jobRepository;
    private readonly IRecurringJobRepository _recurringJobRepository;
    private readonly IEnumerable<IJobHandler> _handlers;
    private readonly IUnitOfWork _unitOfWork;

    public JobExecutionService(IScheduledJobRepository jobRepository, IRecurringJobRepository recurringJobRepository,
        IEnumerable<IJobHandler> handlers, IUnitOfWork unitOfWork)
    {
        _jobRepository = jobRepository;
        _recurringJobRepository = recurringJobRepository;
        _handlers = handlers;
        _unitOfWork = unitOfWork;
    }

    // Saves twice on purpose: the first save claims the job before its code runs, so a second
    // worker that loaded the same job fails its claim with a concurrency conflict and never runs
    // it; the second save records the outcome.
    public async Task RunJobAsync(Guid jobId, DateTime now)
    {
        var job = await _jobRepository.GetAsync(jobId)
            ?? throw new NotFoundException("Posao nije pronađen.");

        job.Start(now);
        await _unitOfWork.SaveChangesAsync();

        var handler = _handlers.FirstOrDefault(candidate => candidate.Kind == job.Kind);
        if (handler is null)
        {
            job.Fail($"Nijedan modul ne izvršava poslove vrste {job.Kind}.", now);
        }
        else
        {
            // The handler is another module's code. Its failure is first recorded as an attempt, then
            // thrown again, so the worker logs the whole exception and not only its message.
            try
            {
                await handler.RunAsync(job.Key, job.Payload);
                job.Succeed();
            }
            catch (Exception exception)
            {
                job.Fail(exception.Message, now);
                await _unitOfWork.SaveChangesAsync();
                throw;
            }
        }
        await _unitOfWork.SaveChangesAsync();
    }

    // Called once at startup, before the worker runs: a job still running then was cut off by a
    // server shutdown. The cut-off run counts as a failed attempt, so the job runs again, or is
    // failed if that was its third attempt. This holds only while the application runs as one server.
    public async Task RecoverInterruptedJobsAsync(DateTime now)
    {
        var interruptedJobs = await _jobRepository.GetRunningAsync();

        foreach (var job in interruptedJobs)
        {
            job.Fail("Posao je prekinut gašenjem servera.", now);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    // Each due recurring job becomes one ordinary scheduled job, due now, keyed by the occurrence it stands for.
    public async Task RunDueRecurringJobsAsync(DateTime now)
    {
        var recurringJobs = await _recurringJobRepository.GetDueAsync(now);

        foreach (var recurringJob in recurringJobs)
        {
            var occurrence = recurringJob.NextRunAt.ToString("O", CultureInfo.InvariantCulture);
            recurringJob.Advance(now);
            _jobRepository.Add(new ScheduledJob(recurringJob.Kind, occurrence, string.Empty, now));
        }
        await _unitOfWork.SaveChangesAsync();
    }
}
