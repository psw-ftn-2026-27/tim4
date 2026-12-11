namespace Jobs.Domain;

// The kind of a job is written as <modul>.<naziv>, for example "games.podsetnik-okupljanje", so the
// overview can show which module a job belongs to. ScheduledJob and RecurringJob both refuse any other kind.
public static class JobKind
{
    public static bool HasModule(string kind)
    {
        var dot = kind.IndexOf('.');
        return dot > 0 && dot < kind.Length - 1;
    }
}
