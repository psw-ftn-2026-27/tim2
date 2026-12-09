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

        // Completed by the XP history player in 95 minutes, the same way as SecondExplorer. The attempt is no longer in
        // progress, so its times are fixed and read back from the database exactly as seeded.
        XpHistoryPlayersCompletedFortress = new(
            TreasureHuntSeed.PublishedFortress.Id,
            Guid.Parse("00000000-0000-0000-0000-0000000000b1"),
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
            Guid.Parse("00000000-0000-0000-0000-0000000000b1"),
            DateTime.UtcNow.AddHours(-2));
        XpHistoryPlayersNorthTrailAfterSolvedQuiz.AnswerQuizQuestion(0, true, 1, DateTime.UtcNow.AddHours(-2).AddMinutes(1));
    }

    public static TreasureHuntAttempt[] All =>
    [
        ThirdExplorersSynagogueTrailPastItsDeadline, SecondExplorersSynagogueTrailWithFailedQuiz, ExplorersNorthTrailWithLastChallengeActivated,
        SecondExplorersKalemegdanTrailAfterSolvedQuiz, ThirdExplorersRetiredCityParkAtQuiz, SecondExplorersCompletedFortress,
        XpHistoryPlayersCompletedFortress, XpHistoryPlayersNorthTrailAfterSolvedQuiz
    ];
}
