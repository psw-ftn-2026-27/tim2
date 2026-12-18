using Exploration.Domain.Tours;

namespace Exploration.Application.TourBrowsing;

// DiscountPercent and DiscountedPrice come from Payment and are null while the tour is not on discount.
public sealed record LocatedTourDto(
    Guid Id,
    string Name,
    string Description,
    TourDifficulty Difficulty,
    List<string> Tags,
    int Price,
    double MarkerLatitude,
    double MarkerLongitude,
    double? LengthKm,
    int? DiscountPercent,
    int? DiscountedPrice);
