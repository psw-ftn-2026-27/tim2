using Exploration.Domain.Locations;
using Exploration.Domain.TourLocationSearchRecords;
using Exploration.Domain.Tours;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourLocationSearchRecordSeed
{
    public static readonly TourLocationSearchRecord NoviSadTenKmEasyWalkingHistoryWithTwoResults = new(
        new SearchArea(new Location(45.2551, 19.8452), 10), "tvrđava", [TourDifficulty.Easy], ["istorija"],
        [TransportMode.Walking], 0, 2000, 1, 15, 2, new DateTime(2026, 2, 10, 9, 30, 0, DateTimeKind.Utc));

    public static readonly TourLocationSearchRecord KragujevacSearchAtTheStartOfMarchSecondWithFourResults = new(
        new SearchArea(new Location(44.0128, 20.9114), 3), null, null, null,
        null, null, null, null, null, 4, new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord KragujevacSearchAtTheEndOfMarchFifteenthWithNoResults = new(
        new SearchArea(new Location(44.02, 20.92), 10), null, null, null,
        null, null, null, null, null, 0, new DateTime(2026, 3, 15, 23, 59, 59, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord KragujevacSearchOnMarchNinthWithTwoResults = new(
        new SearchArea(new Location(44.005, 20.905), 1), null, null, null,
        null, null, null, null, null, 2, new DateTime(2026, 3, 9, 12, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord KragujevacSearchJustBeforeMarchSecondWithSevenResults = new(
        new SearchArea(new Location(44.0128, 20.9114), 3), null, null, null,
        null, null, null, null, null, 7, new DateTime(2026, 3, 1, 23, 59, 59, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord KragujevacSearchAtMidnightAfterMarchFifteenthWithSevenResults = new(
        new SearchArea(new Location(44.0128, 20.9114), 3), null, null, null,
        null, null, null, null, null, 7, new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord WideSearchEightKmNorthOfKragujevacOnMarchNinthWithNineResults = new(
        new SearchArea(new Location(44.085, 20.9114), 50), null, null, null,
        null, null, null, null, null, 9, new DateTime(2026, 3, 9, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourLocationSearchRecord CacakEasyModerateNatureWineSearchUpTo2000 = new(
        new SearchArea(new Location(43.8914, 20.3497), 5), null, [TourDifficulty.Easy, TourDifficulty.Moderate], ["priroda", "vino", "vino"],
        null, 0, 2000, null, null, 1, new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord CacakModerateNatureHistorySearchUpTo2000 = new(
        new SearchArea(new Location(43.892, 20.35), 5), null, [TourDifficulty.Moderate], ["priroda", "istorija"],
        null, 0, 2000, null, null, 3, new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord CacakHardCapitalisedNatureMonasterySearchUpTo1500 = new(
        new SearchArea(new Location(43.89, 20.348), 5), null, [TourDifficulty.Hard], ["Priroda", "manastir"],
        null, null, 1500, null, null, 0, new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord CacakSearchWithoutFilters = new(
        new SearchArea(new Location(43.8914, 20.3497), 5), null, null, null,
        null, null, null, null, null, 5, new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SecondCacakSearchWithoutFilters = new(
        new SearchArea(new Location(43.893, 20.351), 5), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord CacakEasyHistoryMonasterySearchFrom500 = new(
        new SearchArea(new Location(43.8914, 20.3497), 5), null, [TourDifficulty.Easy], ["istorija", "manastir"],
        null, 500, null, null, null, 2, new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord CacakModerateEasyWineSearchFrom500 = new(
        new SearchArea(new Location(43.891, 20.349), 5), null, [TourDifficulty.Moderate, TourDifficulty.Easy], ["vino"],
        null, 500, null, null, null, 4, new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord CacakHardSearchUpTo3000 = new(
        new SearchArea(new Location(43.8914, 20.3497), 5), null, [TourDifficulty.Hard], null,
        null, null, 3000, null, null, 2, new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc));

    public static readonly TourLocationSearchRecord FirstOfTenNisCentreSearchesWithNoResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 0, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SecondOfTenNisCentreSearchesWithNoResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 0, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord ThirdOfTenNisCentreSearchesWithOneResult = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord FourthOfTenNisCentreSearchesWithTwoResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 2, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord FifthOfTenNisCentreSearchesWithTwoResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 2, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SixthOfTenNisCentreSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SeventhOfTenNisCentreSearchesWithFourResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 4, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord EighthOfTenNisCentreSearchesWithFiveResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 5, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord NinthOfTenNisCentreSearchesWithSixResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 6, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord TenthOfTenNisCentreSearchesWithFiveResults = new(
        new SearchArea(new Location(43.3215, 21.8958), 2), null, null, null,
        null, null, null, null, null, 5, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));

    public static readonly TourLocationSearchRecord FirstOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SecondOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord ThirdOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord FourthOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord FifthOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SixthOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SeventhOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord EighthOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord NinthOfNineNisNorthSearchesWithOneResult = new(
        new SearchArea(new Location(43.3305, 21.8958), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));

    public static readonly TourLocationSearchRecord FirstOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SecondOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord ThirdOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord FourthOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord FifthOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SixthOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SeventhOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord EighthOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord NinthOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord TenthOfTenNisSouthSearchesWithThreeResults = new(
        new SearchArea(new Location(43.3125, 21.8958), 2), null, null, null,
        null, null, null, null, null, 3, new DateTime(2026, 5, 6, 10, 0, 0, DateTimeKind.Utc));

    public static readonly TourLocationSearchRecord SuboticaSearchAtTheStartOfJuneThird = new(
        new SearchArea(new Location(46.1005, 19.67), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 6, 3, 0, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SuboticaSearchOnJuneFifth = new(
        new SearchArea(new Location(46.1005, 19.67), 2), null, null, null,
        null, null, null, null, null, 0, new DateTime(2026, 6, 5, 14, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SuboticaSearchOnJuneSeventeenth = new(
        new SearchArea(new Location(46.101, 19.671), 2), null, null, null,
        null, null, null, null, null, 2, new DateTime(2026, 6, 17, 9, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SuboticaSearchLateOnJuneTwentyFourth = new(
        new SearchArea(new Location(46.1005, 19.67), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 6, 24, 23, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SuboticaSearchOnJuneSecond = new(
        new SearchArea(new Location(46.1005, 19.67), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SuboticaSearchOnJuneTwentyFifth = new(
        new SearchArea(new Location(46.1005, 19.67), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 6, 25, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourLocationSearchRecord SearchOneKmNorthOfSuboticaOnJuneSeventeenth = new(
        new SearchArea(new Location(46.1105, 19.67), 2), null, null, null,
        null, null, null, null, null, 1, new DateTime(2026, 6, 17, 9, 0, 0, DateTimeKind.Utc));

    public static readonly TourLocationSearchRecord ValjevoSearchTwoDaysAgoWithOneResult = new(
        new SearchArea(new Location(44.2751, 19.8982), 2), null, null, null,
        null, null, null, null, null, 1, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord ValjevoSearchYesterdayWithNoResults = new(
        new SearchArea(new Location(44.2751, 19.8982), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-1));

    public static readonly TourLocationSearchRecord FirstOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord SecondOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord ThirdOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord FourthOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord FifthOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord SixthOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord SeventhOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord EighthOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord NinthOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord TenthOfTenSabacSearchesTwoDaysAgoWithNoResults = new(
        new SearchArea(new Location(44.7553, 19.6923), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));

    public static readonly TourLocationSearchRecord SmederevoSearchThreeDaysAgo = new(
        new SearchArea(new Location(44.6653, 20.93), 2), null, null, null,
        null, null, null, null, null, 1, DateTime.UtcNow.AddDays(-3));
    public static readonly TourLocationSearchRecord SmederevoSearchTwoDaysAgo = new(
        new SearchArea(new Location(44.6653, 20.93), 2), null, null, null,
        null, null, null, null, null, 0, DateTime.UtcNow.AddDays(-2));
    public static readonly TourLocationSearchRecord SmederevoSearchInTwoDays = new(
        new SearchArea(new Location(44.6653, 20.93), 2), null, null, null,
        null, null, null, null, null, 2, DateTime.UtcNow.AddDays(2));

    public static TourLocationSearchRecord[] All =>
    [
        NoviSadTenKmEasyWalkingHistoryWithTwoResults, KragujevacSearchAtTheStartOfMarchSecondWithFourResults,
        KragujevacSearchAtTheEndOfMarchFifteenthWithNoResults, KragujevacSearchOnMarchNinthWithTwoResults,
        KragujevacSearchJustBeforeMarchSecondWithSevenResults, KragujevacSearchAtMidnightAfterMarchFifteenthWithSevenResults,
        WideSearchEightKmNorthOfKragujevacOnMarchNinthWithNineResults, CacakEasyModerateNatureWineSearchUpTo2000,
        CacakModerateNatureHistorySearchUpTo2000, CacakHardCapitalisedNatureMonasterySearchUpTo1500,
        CacakSearchWithoutFilters, SecondCacakSearchWithoutFilters,
        CacakEasyHistoryMonasterySearchFrom500, CacakModerateEasyWineSearchFrom500,
        CacakHardSearchUpTo3000, FirstOfTenNisCentreSearchesWithNoResults,
        SecondOfTenNisCentreSearchesWithNoResults, ThirdOfTenNisCentreSearchesWithOneResult,
        FourthOfTenNisCentreSearchesWithTwoResults, FifthOfTenNisCentreSearchesWithTwoResults,
        SixthOfTenNisCentreSearchesWithThreeResults, SeventhOfTenNisCentreSearchesWithFourResults,
        EighthOfTenNisCentreSearchesWithFiveResults, NinthOfTenNisCentreSearchesWithSixResults,
        TenthOfTenNisCentreSearchesWithFiveResults, FirstOfNineNisNorthSearchesWithOneResult,
        SecondOfNineNisNorthSearchesWithOneResult, ThirdOfNineNisNorthSearchesWithOneResult,
        FourthOfNineNisNorthSearchesWithOneResult, FifthOfNineNisNorthSearchesWithOneResult,
        SixthOfNineNisNorthSearchesWithOneResult, SeventhOfNineNisNorthSearchesWithOneResult,
        EighthOfNineNisNorthSearchesWithOneResult, NinthOfNineNisNorthSearchesWithOneResult,
        FirstOfTenNisSouthSearchesWithThreeResults, SecondOfTenNisSouthSearchesWithThreeResults,
        ThirdOfTenNisSouthSearchesWithThreeResults, FourthOfTenNisSouthSearchesWithThreeResults,
        FifthOfTenNisSouthSearchesWithThreeResults, SixthOfTenNisSouthSearchesWithThreeResults,
        SeventhOfTenNisSouthSearchesWithThreeResults, EighthOfTenNisSouthSearchesWithThreeResults,
        NinthOfTenNisSouthSearchesWithThreeResults, TenthOfTenNisSouthSearchesWithThreeResults,
        SuboticaSearchAtTheStartOfJuneThird, SuboticaSearchOnJuneFifth,
        SuboticaSearchOnJuneSeventeenth, SuboticaSearchLateOnJuneTwentyFourth,
        SuboticaSearchOnJuneSecond, SuboticaSearchOnJuneTwentyFifth,
        SearchOneKmNorthOfSuboticaOnJuneSeventeenth, ValjevoSearchTwoDaysAgoWithOneResult,
        ValjevoSearchYesterdayWithNoResults, FirstOfTenSabacSearchesTwoDaysAgoWithNoResults,
        SecondOfTenSabacSearchesTwoDaysAgoWithNoResults, ThirdOfTenSabacSearchesTwoDaysAgoWithNoResults,
        FourthOfTenSabacSearchesTwoDaysAgoWithNoResults, FifthOfTenSabacSearchesTwoDaysAgoWithNoResults,
        SixthOfTenSabacSearchesTwoDaysAgoWithNoResults, SeventhOfTenSabacSearchesTwoDaysAgoWithNoResults,
        EighthOfTenSabacSearchesTwoDaysAgoWithNoResults, NinthOfTenSabacSearchesTwoDaysAgoWithNoResults,
        TenthOfTenSabacSearchesTwoDaysAgoWithNoResults, SmederevoSearchThreeDaysAgo,
        SmederevoSearchTwoDaysAgo, SmederevoSearchInTwoDays
    ];
}
