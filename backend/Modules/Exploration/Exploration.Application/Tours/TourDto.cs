using Exploration.Domain.Tours;

namespace Exploration.Application.Tours;

// DiscountPercent and DiscountedPrice come from Payment and are filled in by TourBrowsingQueries for
// the published list; they are null while the tour is not on discount. Their default values let
// AutoMapper build the DTO from a Tour, which knows nothing of discounts.
public sealed record TourDto(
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
    int? DiscountPercent = null,
    int? DiscountedPrice = null);
