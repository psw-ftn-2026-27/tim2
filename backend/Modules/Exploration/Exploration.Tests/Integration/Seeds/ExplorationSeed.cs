namespace Exploration.Tests.Integration.Seeds;

internal static class ExplorationSeed
{
    public static object[] All => [.. TourSeed.All, .. TourPreferenceSeed.All, .. TourLocationSearchRecordSeed.All, .. TourSessionSeed.All, .. SurveySeed.All, .. SurveyAnswerSeed.All, .. TourReviewSeed.All, .. PreferredRegionsSeed.All];
}
