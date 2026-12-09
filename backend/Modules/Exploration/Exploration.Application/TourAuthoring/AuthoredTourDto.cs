using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourAuthoring;

// A tour on the author's own list, with the indicators that let the author compare their tours.
// Both indicators are null for a draft, and the completion rate also when no session has a known outcome.
public sealed record AuthoredTourDto(
    Guid Id,
    Guid AuthorId,
    string Name,
    string Description,
    TourDifficulty Difficulty,
    List<string> Tags,
    TourStatus Status,
    DateTime? PublishedAt,
    List<TransportTimeDto> TransportTimes,
    RecommendedGroupSizeDto? RecommendedGroupSize,
    int Price,
    DateTime? ArchivedAt,
    double? LengthKm,
    int? TotalSessions,
    double? CompletionRate);
