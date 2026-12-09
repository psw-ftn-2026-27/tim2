using Games.Domain.QuizAttempts;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class QuizAttemptSeed
{
    public static readonly QuizAttempt ExplorersDanubeParkAfterFirstAnswer;
    public static readonly QuizAttempt ExplorersFishermansIslandSolvedWithOneOfTwo;
    public static readonly QuizAttempt ThirdExplorersDanubeParkSolvedWithTwoOfThree;
    public static readonly QuizAttempt SecondExplorersSynagogueWithoutAnswers;
    public static readonly QuizAttempt XpHistoryPlayersSynagogueSolvedWithOneOfOne;
    public static readonly QuizAttempt XpHistoryPlayersDanubeParkSolvedWithNoneOfThree;
    public static readonly QuizAttempt XpHistoryPlayersDeletedQuizSolvedWithOneOfOne;
    public static readonly QuizAttempt XpHistoryOtherPlayersSynagogueSolvedWithOneOfOne;

    static QuizAttemptSeed()
    {
        ExplorersDanubeParkAfterFirstAnswer = new(
            QuizSeed.PublishedDanubePark.Id,
            WellKnownUsers.Explorer,
            QuizSeed.PublishedDanubePark.Questions.Count,
            new DateTime(2026, 11, 16, 9, 0, 0, DateTimeKind.Utc));
        ExplorersDanubeParkAfterFirstAnswer.RecordAnswer(
            new QuizAnswer(1, true, new DateTime(2026, 11, 16, 9, 1, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedDanubePark.Xp);

        // Solved while the quiz carried 60 XP; the quiz was later repeated and changed to 90 XP.
        ExplorersFishermansIslandSolvedWithOneOfTwo = new(
            QuizSeed.RepeatedFishermansIslandWithMoreXp.Id,
            WellKnownUsers.Explorer,
            2,
            new DateTime(2026, 11, 15, 14, 0, 0, DateTimeKind.Utc));
        ExplorersFishermansIslandSolvedWithOneOfTwo.RecordAnswer(
            new QuizAnswer(0, true, new DateTime(2026, 11, 15, 14, 1, 0, DateTimeKind.Utc)),
            60);
        ExplorersFishermansIslandSolvedWithOneOfTwo.RecordAnswer(
            new QuizAnswer(1, false, new DateTime(2026, 11, 15, 14, 2, 0, DateTimeKind.Utc)),
            60);

        ThirdExplorersDanubeParkSolvedWithTwoOfThree = new(
            QuizSeed.PublishedDanubePark.Id,
            WellKnownUsers.ThirdExplorer,
            QuizSeed.PublishedDanubePark.Questions.Count,
            new DateTime(2026, 11, 14, 10, 0, 0, DateTimeKind.Utc));
        ThirdExplorersDanubeParkSolvedWithTwoOfThree.RecordAnswer(
            new QuizAnswer(1, true, new DateTime(2026, 11, 14, 10, 1, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedDanubePark.Xp);
        ThirdExplorersDanubeParkSolvedWithTwoOfThree.RecordAnswer(
            new QuizAnswer(0, true, new DateTime(2026, 11, 14, 10, 2, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedDanubePark.Xp);
        ThirdExplorersDanubeParkSolvedWithTwoOfThree.RecordAnswer(
            new QuizAnswer(1, false, new DateTime(2026, 11, 14, 10, 3, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedDanubePark.Xp);

        // PublishedSynagogue has a single question, so the next answer is the last one.
        SecondExplorersSynagogueWithoutAnswers = new(
            QuizSeed.PublishedSynagogue.Id,
            WellKnownUsers.SecondExplorer,
            QuizSeed.PublishedSynagogue.Questions.Count,
            new DateTime(2026, 11, 16, 12, 0, 0, DateTimeKind.Utc));

        // The XP history player is not one of WellKnownUsers, so these attempts change nothing other tests read.
        XpHistoryPlayersSynagogueSolvedWithOneOfOne = new(
            QuizSeed.PublishedSynagogue.Id,
            Guid.Parse("00000000-0000-0000-0000-0000000000b1"),
            QuizSeed.PublishedSynagogue.Questions.Count,
            new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc));
        XpHistoryPlayersSynagogueSolvedWithOneOfOne.RecordAnswer(
            new QuizAnswer(0, true, new DateTime(2026, 11, 20, 10, 1, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedSynagogue.Xp);

        // Every answer is wrong, so the solved attempt earned 0 XP.
        XpHistoryPlayersDanubeParkSolvedWithNoneOfThree = new(
            QuizSeed.PublishedDanubePark.Id,
            Guid.Parse("00000000-0000-0000-0000-0000000000b1"),
            QuizSeed.PublishedDanubePark.Questions.Count,
            new DateTime(2026, 11, 21, 9, 0, 0, DateTimeKind.Utc));
        XpHistoryPlayersDanubeParkSolvedWithNoneOfThree.RecordAnswer(
            new QuizAnswer(0, false, new DateTime(2026, 11, 21, 9, 1, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedDanubePark.Xp);
        XpHistoryPlayersDanubeParkSolvedWithNoneOfThree.RecordAnswer(
            new QuizAnswer(1, false, new DateTime(2026, 11, 21, 9, 2, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedDanubePark.Xp);
        XpHistoryPlayersDanubeParkSolvedWithNoneOfThree.RecordAnswer(
            new QuizAnswer(2, false, new DateTime(2026, 11, 21, 9, 3, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedDanubePark.Xp);

        // Its quiz carried 50 XP and was deleted afterwards, so no seeded quiz has this ID.
        XpHistoryPlayersDeletedQuizSolvedWithOneOfOne = new(
            Guid.Parse("00000000-0000-0000-0000-0000000000c1"),
            Guid.Parse("00000000-0000-0000-0000-0000000000b1"),
            1,
            new DateTime(2026, 11, 18, 11, 0, 0, DateTimeKind.Utc));
        XpHistoryPlayersDeletedQuizSolvedWithOneOfOne.RecordAnswer(
            new QuizAnswer(0, true, new DateTime(2026, 11, 18, 11, 1, 0, DateTimeKind.Utc)),
            50);

        XpHistoryOtherPlayersSynagogueSolvedWithOneOfOne = new(
            QuizSeed.PublishedSynagogue.Id,
            Guid.Parse("00000000-0000-0000-0000-0000000000b2"),
            QuizSeed.PublishedSynagogue.Questions.Count,
            new DateTime(2026, 11, 22, 10, 0, 0, DateTimeKind.Utc));
        XpHistoryOtherPlayersSynagogueSolvedWithOneOfOne.RecordAnswer(
            new QuizAnswer(0, true, new DateTime(2026, 11, 22, 10, 1, 0, DateTimeKind.Utc)),
            QuizSeed.PublishedSynagogue.Xp);
    }

    public static QuizAttempt[] All =>
    [
        ExplorersDanubeParkAfterFirstAnswer, ExplorersFishermansIslandSolvedWithOneOfTwo, ThirdExplorersDanubeParkSolvedWithTwoOfThree, SecondExplorersSynagogueWithoutAnswers,
        XpHistoryPlayersSynagogueSolvedWithOneOfOne, XpHistoryPlayersDanubeParkSolvedWithNoneOfThree, XpHistoryPlayersDeletedQuizSolvedWithOneOfOne, XpHistoryOtherPlayersSynagogueSolvedWithOneOfOne
    ];
}
