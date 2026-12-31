using Exploration.Domain.TourPreferences;

namespace Exploration.Application.RegionOfferOverview;

// The prices and the length are null when the region has no tours. MatchingTourCount is null when MissingCriteria is
// not empty; all three criteria are missing when the tourist has no preferences. NearestTour is null when the start of
// every tour is hidden for the tourist, or there are no tours.
public sealed record RegionOfferDto(
    int TourCount,
    int? LowestPrice,
    int? HighestPrice,
    double? AverageLengthKm,
    int RecentTourCount,
    int? MatchingTourCount,
    List<PreferenceCriterion> MissingCriteria,
    List<AverageTransportTimeDto> AverageTimes,
    NearestTourDto? NearestTour);
