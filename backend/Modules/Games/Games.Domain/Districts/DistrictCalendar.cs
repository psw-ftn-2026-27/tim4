namespace Games.Domain.Districts;

public static class DistrictCalendar
{
    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    public static DateOnly Day(DateTime utcTime) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcTime, TimeZone));

    public static DateTime StartOfDay(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), TimeZone);

    public static DateOnly StartOfWeek(DateOnly day) =>
        day.AddDays(-((int)day.DayOfWeek + 6) % 7);
}
