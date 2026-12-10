namespace Jobs.Contracts;

// The code of one kind of job. It lives in the module the job belongs to and is registered in
// that module's AddXxxModule, so Jobs runs the module's code without referencing the module.
// A job may run again after a failure, so the handler first checks whether its change was
// already made.
public interface IJobHandler
{
    string Kind { get; }

    Task RunAsync(string key, string payload);
}
