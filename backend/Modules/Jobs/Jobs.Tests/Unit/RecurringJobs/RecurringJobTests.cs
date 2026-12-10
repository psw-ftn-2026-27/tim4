using FluentAssertions;
using Jobs.Domain.RecurringJobs;
using Shared.Domain.Exceptions;
using Xunit;

namespace Jobs.Tests.Unit.RecurringJobs;

public sealed class RecurringJobTests
{
    private static readonly DateTime FirstRunAt = new(2027, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(210, 240)]
    [InlineData(180, 240)]
    public void After_several_missed_occurrences_the_next_one_is_the_first_after_now(
        int minutesSinceFirstRun, int expectedMinutesSinceFirstRun)
    {
        var job = new RecurringJob("games.provera-isteklih-ciljeva", TimeSpan.FromHours(1), FirstRunAt);

        job.Advance(FirstRunAt.AddMinutes(minutesSinceFirstRun));

        job.NextRunAt.Should().Be(FirstRunAt.AddMinutes(expectedMinutesSinceFirstRun));
    }

    [Theory]
    [InlineData("provera-isteklih-ciljeva")]
    [InlineData(".provera-isteklih-ciljeva")]
    [InlineData("games.")]
    public void A_periodic_job_whose_kind_does_not_start_with_a_module_name_cannot_be_registered(string kind)
    {
        var register = () => new RecurringJob(kind, TimeSpan.FromHours(1), FirstRunAt);

        register.Should().Throw<DomainException>();
    }
}
