using Exploration.Domain.Regions;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.TourPreferences;

namespace Exploration.Domain.Tours;

public sealed class TourRecommender
{
    private readonly TourPreferenceMatcher _preferenceMatcher;

    public TourRecommender(TourPreferenceMatcher preferenceMatcher)
    {
        _preferenceMatcher = preferenceMatcher;
    }

    // One recommendation for each tourist with at least one reason, holding all of their reasons.
    public List<TourRecommendation> Recommend(Tour tour, List<TourPreference> preferences, List<SurveyAnswer> answers,
        List<PreferredRegions> regions)
    {
        var matchingTourists = preferences
            .Where(preference => _preferenceMatcher.Matches(preference, tour))
            .Select(preference => preference.TouristId)
            .ToHashSet();
        var answeringTourists = answers
            .Where(answer => answer.SurveyId == tour.SourceSurveyId)
            .Select(answer => answer.TouristId)
            .ToHashSet();
        var regionNames = FindRegionNames(tour, regions);

        return matchingTourists
            .Union(answeringTourists)
            .Union(regionNames.Keys)
            .Where(touristId => touristId != tour.AuthorId)
            .Select(touristId => new TourRecommendation(
                touristId,
                matchingTourists.Contains(touristId),
                answeringTourists.Contains(touristId),
                regionNames.GetValueOrDefault(touristId)))
            .ToList();
    }

    // For each tourist, the name of their region with the first key point. There is at most one, because the regions
    // of a tourist do not overlap. A hidden first key point counts too.
    private static Dictionary<Guid, string> FindRegionNames(Tour tour, List<PreferredRegions> regions)
    {
        var start = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 1).Location;

        var names = new Dictionary<Guid, string>();
        foreach (var touristRegions in regions)
        {
            var region = touristRegions.Regions.FirstOrDefault(region => region.Area.Contains(start));
            if (region is not null)
            {
                names.Add(touristRegions.TouristId, region.Name);
            }
        }
        return names;
    }
}
