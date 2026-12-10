using Exploration.Domain.Tours;

namespace Exploration.Application.KeyPointAuthoring;

// The details are in order: a detail's number is its place in the list, starting from 1.
public sealed record KeyPointWithDetailsDto(
    string KeyPointName,
    string ImageAddress,
    TourStatus TourStatus,
    List<KeyPointDetailDto> Details);
