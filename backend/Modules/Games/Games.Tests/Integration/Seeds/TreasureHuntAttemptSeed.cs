using Games.Domain.Locations;
using Games.Domain.TreasureHuntAttempts;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

// Times are relative to the moment the tests run, so an attempt meant to be in progress is still within its 24 h deadline.
internal static class TreasureHuntAttemptSeed
{
    public static readonly TreasureHuntAttempt ThirdExplorersSynagogueTrailPastItsDeadline;
    public static readonly TreasureHuntAttempt SecondExplorersSynagogueTrailWithFailedQuiz;
    public static readonly TreasureHuntAttempt ExplorersNorthTrailWithLastChallengeActivated;
    public static readonly TreasureHuntAttempt SecondExplorersKalemegdanTrailAfterSolvedQuiz;
    public static readonly TreasureHuntAttempt ThirdExplorersRetiredCityParkAtQuiz;
    public static readonly TreasureHuntAttempt SecondExplorersCompletedFortress;
    public static readonly TreasureHuntAttempt ThirdExplorersFortressPastItsDeadline;
    public static readonly TreasureHuntAttempt ExplorersFortressAbandonedByThePlayer;
    public static readonly TreasureHuntAttempt ExplorersFortressAtQuiz;
    public static readonly TreasureHuntAttempt ExplorersQuayAbandonedByThePlayer;
    public static readonly TreasureHuntAttempt ExplorersQuayCompletedInAnHour;
    public static readonly TreasureHuntAttempt ThirdExplorersQuayCompletedInAnHourOnALaterDay;
    public static readonly TreasureHuntAttempt SecondExplorersQuayCompletedInHalfAnHour;
    public static readonly TreasureHuntAttempt UnknownPlayersQuayCompletedInFortyFiveMinutes;
    public static readonly TreasureHuntAttempt XpHistoryPlayersCompletedFortress;
    public static readonly TreasureHuntAttempt XpHistoryPlayersNorthTrailAfterSolvedQuiz;

    static TreasureHuntAttemptSeed()
    {
        // Started two days ago and never continued; no command or start has written the Abandoned status yet.
        ThirdExplorersSynagogueTrailPastItsDeadline = new(
            TreasureHuntSeed.PublishedSynagogueTrail.Id,
            WellKnownUsers.ThirdExplorer,
            DateTime.UtcNow.AddDays(-2));

        SecondExplorersSynagogueTrailWithFailedQuiz = new(
            TreasureHuntSeed.PublishedSynagogueTrail.Id,
            WellKnownUsers.SecondExplorer,
            DateTime.UtcNow.AddHours(-1));
        SecondExplorersSynagogueTrailWithFailedQuiz.AnswerQuizQuestion(0, false, 2, DateTime.UtcNow.AddMinutes(-58));
        SecondExplorersSynagogueTrailWithFailedQuiz.AnswerQuizQuestion(1, false, 2, DateTime.UtcNow.AddMinutes(-57));

        // The quiz and the first location challenge are solved, and the last location challenge is activated without discoveries.
        ExplorersNorthTrailWithLastChallengeActivated = new(
            TreasureHuntSeed.PublishedNorthTrail.Id,
            WellKnownUsers.Explorer,
            DateTime.UtcNow.AddHours(-3));
        ExplorersNorthTrailWithLastChallengeActivated.AnswerQuizQuestion(0, true, 1, DateTime.UtcNow.AddHours(-3).AddMinutes(2));
        ExplorersNorthTrailWithLastChallengeActivated.ActivateLocationChallenge(
            TreasureHuntSeed.PublishedNorthTrail.LocationChallenges, new Location(45.2690, 19.8335), 20, DateTime.UtcNow.AddHours(-2));
        ExplorersNorthTrailWithLastChallengeActivated.DiscoverPoints(
            TreasureHuntSeed.PublishedNorthTrail.LocationChallenges, new Location(45.2699, 19.8335), TreasureHuntSeed.PublishedNorthTrail.Xp, DateTime.UtcNow.AddHours(-2).AddMinutes(10));
        ExplorersNorthTrailWithLastChallengeActivated.ActivateLocationChallenge(
            TreasureHuntSeed.PublishedNorthTrail.LocationChallenges, new Location(45.2662, 19.8335), 20, DateTime.UtcNow.AddHours(-1));

        // The first location challenge is the current one and is not activated yet; the one after it stays locked.
        SecondExplorersKalemegdanTrailAfterSolvedQuiz = new(
            TreasureHuntSeed.PublishedKalemegdanTrail.Id,
            WellKnownUsers.SecondExplorer,
            DateTime.UtcNow.AddHours(-2));
        SecondExplorersKalemegdanTrailAfterSolvedQuiz.AnswerQuizQuestion(0, true, 1, DateTime.UtcNow.AddHours(-2).AddMinutes(1));

        // Started while the treasure hunt was published; it was retired afterwards.
        ThirdExplorersRetiredCityParkAtQuiz = new(
            TreasureHuntSeed.RetiredCityPark.Id,
            WellKnownUsers.ThirdExplorer,
            DateTime.UtcNow.AddHours(-1));

        // Started three days ago and completed 95 minutes later, standing on each start location and then on each hidden point.
        SecondExplorersCompletedFortress = new(
            TreasureHuntSeed.PublishedFortress.Id,
            WellKnownUsers.SecondExplorer,
            DateTime.UtcNow.AddDays(-3));
        SecondExplorersCompletedFortress.AnswerQuizQuestion(0, true, 1, DateTime.UtcNow.AddDays(-3).AddMinutes(5));
        SecondExplorersCompletedFortress.ActivateLocationChallenge(
            TreasureHuntSeed.PublishedFortress.LocationChallenges, new Location(45.2530, 19.8640), 20, DateTime.UtcNow.AddDays(-3).AddMinutes(20));
        SecondExplorersCompletedFortress.DiscoverPoints(
            TreasureHuntSeed.PublishedFortress.LocationChallenges, new Location(45.2539, 19.8640), TreasureHuntSeed.PublishedFortress.Xp, DateTime.UtcNow.AddDays(-3).AddMinutes(40));
        SecondExplorersCompletedFortress.ActivateLocationChallenge(
            TreasureHuntSeed.PublishedFortress.LocationChallenges, new Location(45.2515, 19.8650), 20, DateTime.UtcNow.AddDays(-3).AddMinutes(70));
        SecondExplorersCompletedFortress.DiscoverPoints(
            TreasureHuntSeed.PublishedFortress.LocationChallenges, new Location(45.2506, 19.8650), TreasureHuntSeed.PublishedFortress.Xp, DateTime.UtcNow.AddDays(-3).AddMinutes(95));

        // Started two days ago and never continued, so it counts as abandoned although it is still stored as in progress.
        ThirdExplorersFortressPastItsDeadline = new(
            TreasureHuntSeed.PublishedFortress.Id,
            WellKnownUsers.ThirdExplorer,
            DateTime.UtcNow.AddDays(-2));

        ExplorersFortressAbandonedByThePlayer = new(
            TreasureHuntSeed.PublishedFortress.Id,
            WellKnownUsers.Explorer,
            DateTime.UtcNow.AddHours(-5));
        ExplorersFortressAbandonedByThePlayer.Abandon(DateTime.UtcNow.AddHours(-4));

        // Started again after the abandoned attempt and still within its deadline.
        ExplorersFortressAtQuiz = new(
            TreasureHuntSeed.PublishedFortress.Id,
            WellKnownUsers.Explorer,
            DateTime.UtcNow.AddHours(-1));

        // The completed attempts of the quay share one starting moment, so two of them last exactly one hour.
        var quayStart = DateTime.UtcNow.AddDays(-10);

        ExplorersQuayAbandonedByThePlayer = new(
            TreasureHuntSeed.RetiredQuay.Id,
            WellKnownUsers.Explorer,
            quayStart);
        ExplorersQuayAbandonedByThePlayer.Abandon(quayStart.AddMinutes(10));

        ExplorersQuayCompletedInAnHour = new(
            TreasureHuntSeed.RetiredQuay.Id,
            WellKnownUsers.Explorer,
            quayStart.AddDays(1));
        ExplorersQuayCompletedInAnHour.AnswerQuizQuestion(0, true, 1, quayStart.AddDays(1).AddMinutes(5));
        ExplorersQuayCompletedInAnHour.ActivateLocationChallenge(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2500, 19.8550), 20, quayStart.AddDays(1).AddMinutes(15));
        ExplorersQuayCompletedInAnHour.DiscoverPoints(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2509, 19.8550), TreasureHuntSeed.RetiredQuay.Xp, quayStart.AddDays(1).AddMinutes(30));
        ExplorersQuayCompletedInAnHour.ActivateLocationChallenge(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2440, 19.8480), 20, quayStart.AddDays(1).AddMinutes(45));
        ExplorersQuayCompletedInAnHour.DiscoverPoints(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2431, 19.8480), TreasureHuntSeed.RetiredQuay.Xp, quayStart.AddDays(1).AddMinutes(60));

        // Lasts as long as ExplorersQuayCompletedInAnHour, but is completed a day later.
        ThirdExplorersQuayCompletedInAnHourOnALaterDay = new(
            TreasureHuntSeed.RetiredQuay.Id,
            WellKnownUsers.ThirdExplorer,
            quayStart.AddDays(2));
        ThirdExplorersQuayCompletedInAnHourOnALaterDay.AnswerQuizQuestion(0, true, 1, quayStart.AddDays(2).AddMinutes(10));
        ThirdExplorersQuayCompletedInAnHourOnALaterDay.ActivateLocationChallenge(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2500, 19.8550), 20, quayStart.AddDays(2).AddMinutes(20));
        ThirdExplorersQuayCompletedInAnHourOnALaterDay.DiscoverPoints(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2509, 19.8550), TreasureHuntSeed.RetiredQuay.Xp, quayStart.AddDays(2).AddMinutes(35));
        ThirdExplorersQuayCompletedInAnHourOnALaterDay.ActivateLocationChallenge(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2440, 19.8480), 20, quayStart.AddDays(2).AddMinutes(50));
        ThirdExplorersQuayCompletedInAnHourOnALaterDay.DiscoverPoints(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2431, 19.8480), TreasureHuntSeed.RetiredQuay.Xp, quayStart.AddDays(2).AddMinutes(60));

        // Completed last, but in the shortest time.
        SecondExplorersQuayCompletedInHalfAnHour = new(
            TreasureHuntSeed.RetiredQuay.Id,
            WellKnownUsers.SecondExplorer,
            quayStart.AddDays(3));
        SecondExplorersQuayCompletedInHalfAnHour.AnswerQuizQuestion(0, true, 1, quayStart.AddDays(3).AddMinutes(3));
        SecondExplorersQuayCompletedInHalfAnHour.ActivateLocationChallenge(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2500, 19.8550), 20, quayStart.AddDays(3).AddMinutes(8));
        SecondExplorersQuayCompletedInHalfAnHour.DiscoverPoints(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2509, 19.8550), TreasureHuntSeed.RetiredQuay.Xp, quayStart.AddDays(3).AddMinutes(15));
        SecondExplorersQuayCompletedInHalfAnHour.ActivateLocationChallenge(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2440, 19.8480), 20, quayStart.AddDays(3).AddMinutes(20));
        SecondExplorersQuayCompletedInHalfAnHour.DiscoverPoints(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2431, 19.8480), TreasureHuntSeed.RetiredQuay.Xp, quayStart.AddDays(3).AddMinutes(30));

        // SeventhExplorer has no account in the identity schema, so the leaderboard shows this attempt's player as unknown.
        UnknownPlayersQuayCompletedInFortyFiveMinutes = new(
            TreasureHuntSeed.RetiredQuay.Id,
            WellKnownUsers.SeventhExplorer,
            quayStart.AddDays(4));
        UnknownPlayersQuayCompletedInFortyFiveMinutes.AnswerQuizQuestion(0, true, 1, quayStart.AddDays(4).AddMinutes(5));
        UnknownPlayersQuayCompletedInFortyFiveMinutes.ActivateLocationChallenge(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2500, 19.8550), 20, quayStart.AddDays(4).AddMinutes(10));
        UnknownPlayersQuayCompletedInFortyFiveMinutes.DiscoverPoints(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2509, 19.8550), TreasureHuntSeed.RetiredQuay.Xp, quayStart.AddDays(4).AddMinutes(20));
        UnknownPlayersQuayCompletedInFortyFiveMinutes.ActivateLocationChallenge(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2440, 19.8480), 20, quayStart.AddDays(4).AddMinutes(30));
        UnknownPlayersQuayCompletedInFortyFiveMinutes.DiscoverPoints(
            TreasureHuntSeed.RetiredQuay.LocationChallenges, new Location(45.2431, 19.8480), TreasureHuntSeed.RetiredQuay.Xp, quayStart.AddDays(4).AddMinutes(45));

        // Completed by the XP history player in 95 minutes, the same way as SecondExplorer. The attempt is no longer in
        // progress, so its times are fixed and read back from the database exactly as seeded.
        XpHistoryPlayersCompletedFortress = new(
            TreasureHuntSeed.PublishedFortress.Id,
            WellKnownUsers.FourthExplorer,
            new DateTime(2026, 11, 25, 9, 0, 0, DateTimeKind.Utc));
        XpHistoryPlayersCompletedFortress.AnswerQuizQuestion(0, true, 1, new DateTime(2026, 11, 25, 9, 5, 0, DateTimeKind.Utc));
        XpHistoryPlayersCompletedFortress.ActivateLocationChallenge(
            TreasureHuntSeed.PublishedFortress.LocationChallenges, new Location(45.2530, 19.8640), 20, new DateTime(2026, 11, 25, 9, 20, 0, DateTimeKind.Utc));
        XpHistoryPlayersCompletedFortress.DiscoverPoints(
            TreasureHuntSeed.PublishedFortress.LocationChallenges, new Location(45.2539, 19.8640), TreasureHuntSeed.PublishedFortress.Xp, new DateTime(2026, 11, 25, 9, 40, 0, DateTimeKind.Utc));
        XpHistoryPlayersCompletedFortress.ActivateLocationChallenge(
            TreasureHuntSeed.PublishedFortress.LocationChallenges, new Location(45.2515, 19.8650), 20, new DateTime(2026, 11, 25, 10, 10, 0, DateTimeKind.Utc));
        XpHistoryPlayersCompletedFortress.DiscoverPoints(
            TreasureHuntSeed.PublishedFortress.LocationChallenges, new Location(45.2506, 19.8650), TreasureHuntSeed.PublishedFortress.Xp, new DateTime(2026, 11, 25, 10, 35, 0, DateTimeKind.Utc));

        // Only the quiz is solved, so the attempt is still in progress and has awarded no XP.
        XpHistoryPlayersNorthTrailAfterSolvedQuiz = new(
            TreasureHuntSeed.PublishedNorthTrail.Id,
            WellKnownUsers.FourthExplorer,
            DateTime.UtcNow.AddHours(-2));
        XpHistoryPlayersNorthTrailAfterSolvedQuiz.AnswerQuizQuestion(0, true, 1, DateTime.UtcNow.AddHours(-2).AddMinutes(1));
    }

    public static TreasureHuntAttempt[] All =>
    [
        ThirdExplorersSynagogueTrailPastItsDeadline, SecondExplorersSynagogueTrailWithFailedQuiz, ExplorersNorthTrailWithLastChallengeActivated,
        SecondExplorersKalemegdanTrailAfterSolvedQuiz, ThirdExplorersRetiredCityParkAtQuiz, SecondExplorersCompletedFortress,
        ThirdExplorersFortressPastItsDeadline, ExplorersFortressAbandonedByThePlayer, ExplorersFortressAtQuiz,
        ExplorersQuayAbandonedByThePlayer, ExplorersQuayCompletedInAnHour, ThirdExplorersQuayCompletedInAnHourOnALaterDay,
        SecondExplorersQuayCompletedInHalfAnHour, UnknownPlayersQuayCompletedInFortyFiveMinutes,
        XpHistoryPlayersCompletedFortress, XpHistoryPlayersNorthTrailAfterSolvedQuiz
    ];
}
