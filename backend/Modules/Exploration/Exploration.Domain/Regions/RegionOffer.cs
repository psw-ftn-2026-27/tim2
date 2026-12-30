using Exploration.Domain.TourPreferences;

namespace Exploration.Domain.Regions;

// The prices and the length are null when the region has no tours. MatchingTourCount is null when any criterion is
// missing. NearestTour is null when the start of every tour is hidden for the tourist, or there are no tours.
public sealed record RegionOffer(
    int TourCount,
    int? LowestPrice,
    int? HighestPrice,
    double? AverageLengthKm,
    int RecentTourCount,
    int? MatchingTourCount,
    List<PreferenceCriterion> MissingCriteria,
    List<AverageTransportTime> AverageTimes,
    NearestTour? NearestTour);
