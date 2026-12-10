using FluentAssertions;
using Jobs.Domain.ScheduledJobs;
using Shared.Domain.Exceptions;
using Xunit;

namespace Jobs.Tests.Unit.ScheduledJobs;

public sealed class ScheduledJobTests
{
    private static readonly DateTime RunAt = new(2027, 3, 1, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Succeeded_job_cannot_start_again()
    {
        var job = SucceededJob();

        var start = () => job.Start(RunAt.AddHours(1));

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Running_job_cannot_start_again()
    {
        var job = RunningJob();

        var start = () => job.Start(RunAt.AddMinutes(1));

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Job_does_not_start_before_its_moment()
    {
        var job = ScheduledJobAt(RunAt);

        var start = () => job.Start(RunAt.AddSeconds(-1));

        start.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    public void Job_starts_at_its_moment_or_right_away_when_the_moment_has_passed(int minutesLate)
    {
        var job = ScheduledJobAt(RunAt);

        job.Start(RunAt.AddMinutes(minutesLate));

        job.Status.Should().Be(ScheduledJobStatus.Running);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Failed_job_waits_longer_after_each_failure_before_its_next_attempt(int failure)
    {
        var job = ScheduledJobAt(RunAt);
        for (var earlier = 1; earlier < failure; earlier++)
        {
            job.Start(job.RunAt);
            job.Fail("greška", job.RunAt);
        }
        var failedAt = job.RunAt.AddSeconds(5);
        job.Start(failedAt);

        job.Fail("greška", failedAt);

        job.RunAt.Should().Be(failedAt + ScheduledJob.RetryDelay * failure);
    }

    [Theory]
    [InlineData(1, ScheduledJobStatus.Scheduled)]
    [InlineData(2, ScheduledJobStatus.Scheduled)]
    [InlineData(3, ScheduledJobStatus.Failed)]
    public void First_and_second_failure_schedule_the_job_again_and_the_third_makes_it_failed(
        int failure, ScheduledJobStatus expected)
    {
        var job = ScheduledJobAt(RunAt);
        for (var earlier = 1; earlier < failure; earlier++)
        {
            job.Start(job.RunAt);
            job.Fail("greška", job.RunAt);
        }
        job.Start(job.RunAt);

        job.Fail("poslednja greška", job.RunAt);

        job.Status.Should().Be(expected);
        job.Attempts.Should().HaveCount(failure);
        job.Attempts[^1].Error.Should().Be("poslednja greška");
    }

    [Theory]
    [InlineData(ScheduledJobStatus.Succeeded)]
    [InlineData(ScheduledJobStatus.Cancelled)]
    public void Finished_or_cancelled_job_cannot_be_moved(ScheduledJobStatus status)
    {
        var job = JobIn(status);

        var reschedule = () => job.Reschedule(RunAt.AddDays(1));

        reschedule.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(ScheduledJobStatus.Succeeded)]
    [InlineData(ScheduledJobStatus.Cancelled)]
    public void Finished_or_cancelled_job_cannot_be_cancelled(ScheduledJobStatus status)
    {
        var job = JobIn(status);

        var cancel = () => job.Cancel();

        cancel.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(ScheduledJobStatus.Scheduled)]
    [InlineData(ScheduledJobStatus.Running)]
    [InlineData(ScheduledJobStatus.Succeeded)]
    [InlineData(ScheduledJobStatus.Cancelled)]
    public void Only_a_failed_job_can_be_retried(ScheduledJobStatus status)
    {
        var job = JobIn(status);

        var retry = () => job.Retry(RunAt.AddDays(1));

        retry.Should().Throw<DomainException>();
    }

    [Fact]
    public void Retried_job_is_scheduled_for_the_moment_of_the_manual_retry()
    {
        var job = JobIn(ScheduledJobStatus.Failed);
        var retriedAt = RunAt.AddDays(1);

        job.Retry(retriedAt);

        job.Status.Should().Be(ScheduledJobStatus.Scheduled);
        job.RunAt.Should().Be(retriedAt);
    }

    [Fact]
    public void A_failed_manual_attempt_leaves_the_job_failed_with_one_more_recorded_error()
    {
        var job = JobIn(ScheduledJobStatus.Failed);
        var retriedAt = RunAt.AddDays(1);
        job.Retry(retriedAt);
        job.Start(retriedAt);

        job.Fail("greška ručnog pokušaja", retriedAt);

        job.Status.Should().Be(ScheduledJobStatus.Failed);
        job.Attempts.Should().HaveCount(ScheduledJob.MaxAttempts + 1);
        job.Attempts[^1].Error.Should().Be("greška ručnog pokušaja");
    }

    [Theory]
    [InlineData("podsetnik-okupljanje")]
    [InlineData(".podsetnik-okupljanje")]
    [InlineData("games.")]
    public void A_job_whose_kind_does_not_start_with_a_module_name_cannot_be_scheduled(string kind)
    {
        var schedule = () => new ScheduledJob(kind, "team-1", "{}", RunAt);

        schedule.Should().Throw<DomainException>();
    }

    private static ScheduledJob ScheduledJobAt(DateTime runAt)
    {
        return new ScheduledJob("games.podsetnik-okupljanje", "team-1", "{}", runAt);
    }

    private static ScheduledJob RunningJob()
    {
        var job = ScheduledJobAt(RunAt);
        job.Start(RunAt);
        return job;
    }

    private static ScheduledJob SucceededJob()
    {
        var job = RunningJob();
        job.Succeed();
        return job;
    }

    private static ScheduledJob CancelledJob()
    {
        var job = ScheduledJobAt(RunAt);
        job.Cancel();
        return job;
    }

    private static ScheduledJob FailedJob()
    {
        var job = ScheduledJobAt(RunAt);
        for (var attempt = 0; attempt < ScheduledJob.MaxAttempts; attempt++)
        {
            job.Start(job.RunAt);
            job.Fail("greška", job.RunAt);
        }
        return job;
    }

    private static ScheduledJob JobIn(ScheduledJobStatus status) => status switch
    {
        ScheduledJobStatus.Scheduled => ScheduledJobAt(RunAt),
        ScheduledJobStatus.Running => RunningJob(),
        ScheduledJobStatus.Succeeded => SucceededJob(),
        ScheduledJobStatus.Failed => FailedJob(),
        _ => CancelledJob()
    };
}
