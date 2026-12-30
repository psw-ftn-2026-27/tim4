using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.AvailabilityAuthoring;

public sealed class AvailabilityAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;

    public AvailabilityAuthoringQueries(ITourReadRepository tourReadRepository,
        ITourExecutionReadRepository executionReadRepository)
    {
        _tourReadRepository = tourReadRepository;
        _executionReadRepository = executionReadRepository;
    }

    public async Task<List<KeyPointAvailabilityDto>> GetByTourAsync(Guid tourId, Guid authorId)
    {
        var keyPoints = await _tourReadRepository.GetAvailabilityOfAuthoredTourAsync(tourId, authorId)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");
        var reports = await _executionReadRepository.GetPlaceReportsAsync([tourId], PlaceReport.ShownToAuthorSince(DateTime.UtcNow));

        return keyPoints
            .Select(keyPoint =>
            {
                var ofKeyPoint = OpenReports(reports, keyPoint.Id, keyPoint.Availability);
                return keyPoint with
                {
                    ReportCount = ofKeyPoint.Count,
                    LastReportedAt = LastReportedAt(ofKeyPoint),
                    Alternatives = keyPoint.Alternatives
                        .Select(alternative =>
                        {
                            var ofAlternative = OpenReports(reports, alternative.Id, alternative.Availability);
                            return alternative with
                            {
                                ReportCount = ofAlternative.Count,
                                LastReportedAt = LastReportedAt(ofAlternative)
                            };
                        })
                        .ToList()
                };
            })
            .ToList();
    }

    // The author has already answered the reports of a place they closed until further notice.
    private static List<PlaceReport> OpenReports(List<PlaceReport> reports, Guid placeId, AvailabilityDto availability)
    {
        return availability.IsTemporarilyClosed
            ? []
            : reports.Where(report => report.PlaceId == placeId).ToList();
    }

    private static DateTimeOffset? LastReportedAt(List<PlaceReport> reports)
    {
        return reports.MaxBy(report => report.ReportedAt)?.ReportedAt;
    }
}
