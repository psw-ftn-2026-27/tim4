namespace Jobs.Contracts;

// How a module schedules, moves and cancels a one-time job. The module finds its job again by
// kind and its own key (for example a team's ID), so it never stores the job's ID. Times are UTC.
public interface IJobScheduler
{
    Task ScheduleAsync(string kind, string key, string payload, DateTime runAt);
    Task RescheduleAsync(string kind, string key, DateTime runAt);
    Task CancelAsync(string kind, string key);
}
