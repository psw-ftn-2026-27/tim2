namespace Exploration.Domain.Tours;

// The region is only named, so a recommendation never tells where the tour starts.
public sealed record TourRecommendation(Guid TouristId, bool MatchesPreferences, bool IsFromAnsweredSurvey, string? RegionName);
