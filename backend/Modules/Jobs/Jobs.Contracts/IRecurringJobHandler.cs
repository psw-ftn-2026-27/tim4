namespace Jobs.Contracts;

// A job that runs on a schedule, once every Interval. Its schedule is defined in code and set
// when the application starts.
public interface IRecurringJobHandler : IJobHandler
{
    TimeSpan Interval { get; }
}
