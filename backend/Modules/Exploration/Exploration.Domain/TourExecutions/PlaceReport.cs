namespace Exploration.Domain.TourExecutions;

// One tourist's report, made in their session, that a place of the tour is closed.
public sealed record PlaceReport(Guid TourId, Guid PlaceId, Guid TouristId, DateTimeOffset ReportedAt)
{
    private const int DaysShownToAuthor = 7;

    // The author sees a report longer than the tourists, who are warned only on its day.
    public static DateTime ShownToAuthorSince(DateTime now) => now.AddDays(-DaysShownToAuthor);

    // The day is the local one at the given moment, so a report is valid until midnight there.
    public bool IsFromDayOf(DateTimeOffset moment) =>
        ReportedAt.ToOffset(moment.Offset).Date == moment.Date;

    // A tourist is warned only about a report another tourist made on the day of the given moment.
    public bool Warns(Guid touristId, DateTimeOffset moment) =>
        TouristId != touristId && IsFromDayOf(moment);
}
