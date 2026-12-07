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
    }

    public static TreasureHuntAttempt[] All =>
    [
        ThirdExplorersSynagogueTrailPastItsDeadline, SecondExplorersSynagogueTrailWithFailedQuiz, ExplorersNorthTrailWithLastChallengeActivated,
        SecondExplorersKalemegdanTrailAfterSolvedQuiz, ThirdExplorersRetiredCityParkAtQuiz
    ];
}
