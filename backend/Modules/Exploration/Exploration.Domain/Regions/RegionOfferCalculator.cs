using Exploration.Domain.TourPreferences;
using Exploration.Domain.Tours;

namespace Exploration.Domain.Regions;

public sealed class RegionOfferCalculator
{
    private const int RecentDays = 30;
    private const double MetersPerKilometer = 1000;

    private readonly TourPreferenceMatcher _preferenceMatcher;

    public RegionOfferCalculator(TourPreferenceMatcher preferenceMatcher)
    {
        _preferenceMatcher = preferenceMatcher;
    }

    // Authors always see the start of their own tour.
    public bool IsStartHiddenBeforePurchase(Tour tour, Guid touristId)
    {
        return tour.AuthorId != touristId
            && tour.KeyPoints.Any(keyPoint => keyPoint.Order == 1 && !keyPoint.IsVisibleBeforePurchase);
    }

    // A tour with a hidden start counts everywhere except in the choice of the nearest tour, because its distance
    // would tell the tourist where it starts.
    public RegionOffer Calculate(RegionArea area, List<Tour> tours, List<Tour> toursWithHiddenStart,
        TourPreference? preference, DateTime now)
    {
        var missingCriteria = FindMissingCriteria(preference);
        var toursWithVisibleStart = tours.Except(toursWithHiddenStart).ToList();

        return new RegionOffer(
            tours.Count,
            tours.Min(tour => (int?)tour.Price),
            tours.Max(tour => (int?)tour.Price),
            tours.Average(tour => tour.LengthKm),
            tours.Count(tour => tour.PublishedAt >= now.AddDays(-RecentDays)),
            CountMatchingTours(tours, preference, missingCriteria),
            missingCriteria,
            CalculateAverageTimes(tours, preference),
            FindNearestTour(area, toursWithVisibleStart));
    }

    private static List<PreferenceCriterion> FindMissingCriteria(TourPreference? preference)
    {
        var missing = new List<PreferenceCriterion>();
        if (preference is null || preference.Criteria.Difficulties.Count == 0)
        {
            missing.Add(PreferenceCriterion.Difficulty);
        }
        if (preference is null || preference.Criteria.TransportModes.Count == 0)
        {
            missing.Add(PreferenceCriterion.Transport);
        }
        if (preference is null || preference.Criteria.Tags.Count == 0)
        {
            missing.Add(PreferenceCriterion.Tag);
        }
        return missing;
    }

    private int? CountMatchingTours(List<Tour> tours, TourPreference? preference, List<PreferenceCriterion> missingCriteria)
    {
        if (preference is null || missingCriteria.Count > 0)
        {
            return null;
        }
        return tours.Count(tour => _preferenceMatcher.Matches(preference, tour));
    }

    private static List<AverageTransportTime> CalculateAverageTimes(List<Tour> tours, TourPreference? preference)
    {
        if (preference is null)
        {
            return [];
        }

        var times = tours.SelectMany(tour => tour.TransportTimes).ToList();
        return preference.Criteria.TransportModes
            .Order()
            .Select(transport => new AverageTransportTime(
                transport,
                times.Where(time => time.Transport == transport).Average(time => (double?)time.Minutes)))
            .ToList();
    }

    // Of two equally distant tours the one published earlier is chosen.
    private static NearestTour? FindNearestTour(RegionArea area, List<Tour> tours)
    {
        return tours
            .OrderBy(tour => DistanceToStartInKm(area, tour))
            .ThenBy(tour => tour.PublishedAt)
            .Select(tour => new NearestTour(tour.Id, tour.Name, DistanceToStartInKm(area, tour)))
            .FirstOrDefault();
    }

    private static double DistanceToStartInKm(RegionArea area, Tour tour)
    {
        var start = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 1).Location;

        return area.Center.DistanceInMetersTo(start) / MetersPerKilometer;
    }
}
