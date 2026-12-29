using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourBrowsing;

// DiscountPercent and DiscountedPrice come from Payment and are null while the tour is not on discount.
// ResumableSessionId is the tourist's session of the tour that can be resumed, and null when there is none.
public sealed record TourDetailsDto(
    Guid Id,
    string Name,
    string Description,
    TourDifficulty Difficulty,
    List<string> Tags,
    int Price,
    double? LengthKm,
    RecommendedGroupSizeDto? RecommendedGroupSize,
    List<TransportTimeDto> TransportTimes,
    List<TourDetailsKeyPointDto> KeyPoints,
    bool IsPurchased,
    bool IsOwnTour,
    int? DiscountPercent,
    int? DiscountedPrice,
    Guid? ResumableSessionId);
