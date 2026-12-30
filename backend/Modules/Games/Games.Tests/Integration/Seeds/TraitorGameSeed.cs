using Games.Domain.TraitorGames;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class TraitorGameSeed
{
    // Offers and a task phase of three hours, so the offers and the game stay open while the tests run. The traitor of
    // this and the next settings may be away for three hours, so no request in the tests cancels the game.
    private static readonly TraitorGameSettings LongSettings = new(
        TimeSpan.FromHours(3),
        TimeSpan.FromHours(3),
        TimeSpan.FromSeconds(60),
        TimeSpan.FromMinutes(2),
        2,
        TimeSpan.FromMinutes(3),
        TimeSpan.FromHours(3),
        500);

    // A task phase that has already ended and a voting of three hours, which stays open while the tests run.
    private static readonly TraitorGameSettings LongVotingSettings = new(
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(20),
        TimeSpan.FromSeconds(60),
        TimeSpan.FromMinutes(2),
        2,
        TimeSpan.FromHours(3),
        TimeSpan.FromHours(3),
        500);

    // The same, but the traitor may be away for only two minutes.
    private static readonly TraitorGameSettings LongVotingShortAbsenceSettings = new(
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(20),
        TimeSpan.FromSeconds(60),
        TimeSpan.FromMinutes(2),
        2,
        TimeSpan.FromHours(3),
        TimeSpan.FromMinutes(2),
        500);

    // Locks that start an hour after the activation and last three hours, in a task phase of six hours, so one lock
    // lasts and another one is still pending while the tests run. Three locks, so one is left.
    private static readonly TraitorGameSettings LongLockSettings = new(
        TimeSpan.FromHours(3),
        TimeSpan.FromHours(6),
        TimeSpan.FromHours(1),
        TimeSpan.FromHours(3),
        3,
        TimeSpan.FromMinutes(3),
        TimeSpan.FromHours(3),
        500);

    public static readonly TraitorGame SynagogueEveningOfferAwaitingOnlyThirdExplorer;
    public static readonly TraitorGame SynagogueEveningOfferAwaitingExplorerAndThirdExplorer;
    public static readonly TraitorGame SynagogueEveningGameInProgressWithSecondExplorer;
    public static readonly TraitorGame SynagogueEveningGameInProgressWithActiveAndPendingLock;
    public static readonly TraitorGame SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz;
    public static readonly TraitorGame SynagogueEveningGameWithEndedTaskPhase;
    public static readonly TraitorGame SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer;
    public static readonly TraitorGame SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer;
    public static readonly TraitorGame SynagogueEveningGameFinishedWithTeamWinning;
    public static readonly TraitorGame SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes;
    public static readonly TraitorGame SynagogueEveningGameInVotingThatFifthExplorerLeft;
    public static readonly TraitorGame RiverbankGameCancelledWhenTheTraitorLeft;
    public static readonly TraitorGame LibraryGatheringOfferFailedForLackOfPlayers;
    public static readonly TraitorGame LibraryGatheringOfferEndedYesterdayWithTwoConfirmations;

    static TraitorGameSeed()
    {
        SynagogueEveningOfferAwaitingOnlyThirdExplorer = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForOfferAwaitingThirdExplorer.Id,
            [WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer],
            LongSettings,
            DateTime.UtcNow.AddMinutes(-8));
        SynagogueEveningOfferAwaitingOnlyThirdExplorer.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-7));
        SynagogueEveningOfferAwaitingOnlyThirdExplorer.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-7));
        SynagogueEveningOfferAwaitingOnlyThirdExplorer.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-7));

        SynagogueEveningOfferAwaitingExplorerAndThirdExplorer = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForOfferAwaitingExplorer.Id,
            [WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            LongSettings,
            DateTime.UtcNow.AddMinutes(-8));
        SynagogueEveningOfferAwaitingExplorerAndThirdExplorer.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-7));
        SynagogueEveningOfferAwaitingExplorerAndThirdExplorer.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-7));
        SynagogueEveningOfferAwaitingExplorerAndThirdExplorer.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-7));

        // SecondExplorer is first in the order, so their tasks are on the first two points. The first point is a quiz
        // that was published when the game started and has been retired since; SecondExplorer has already answered it
        // correctly. SecondExplorer's saved position is in Belgrade, far from every task, and SixthExplorer has none.
        // FourthExplorer is fifth in the order, so their tasks are on the same two points, and their saved position is
        // at the synagogue, in range of the PublishedSynagogue task. FourthExplorer is left out of the solved run on
        // purpose: the run would give them XP, which the XP history and personal goal tests count.
        SynagogueEveningGameInProgressWithSecondExplorer = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForGameInProgress.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.FourthExplorer],
            LongSettings,
            DateTime.UtcNow.AddMinutes(-18));
        SynagogueEveningGameInProgressWithSecondExplorer.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-17));
        SynagogueEveningGameInProgressWithSecondExplorer.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-17));
        SynagogueEveningGameInProgressWithSecondExplorer.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-17));
        SynagogueEveningGameInProgressWithSecondExplorer.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-17));
        SynagogueEveningGameInProgressWithSecondExplorer.Accept(WellKnownUsers.FourthExplorer, DateTime.UtcNow.AddMinutes(-17));
        SynagogueEveningGameInProgressWithSecondExplorer.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.FourthExplorer],
            WellKnownUsers.SeventhExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddMinutes(-17));
        SynagogueEveningGameInProgressWithSecondExplorer.AnswerTask(
            WellKnownUsers.SecondExplorer, QuizSeed.RetiredSynagogueGarden.Id, new TraitorTaskAnswer(0, true), DateTime.UtcNow.AddMinutes(-10));
        SynagogueEveningGameInProgressWithSecondExplorer.RecordPresence(WellKnownUsers.SeventhExplorer, DateTime.UtcNow);

        // The same players as in the game above, with FourthExplorer, who stands at the synagogue, as the traitor. Its
        // offer ended before theirs, so it is not the latest offer of any player. The lock on PublishedSynagogue lasts,
        // the one on PublishedFreedomSquare is pending, and one lock is left. FourthExplorer and SecondExplorer have
        // their tasks on RetiredSynagogueGarden and PublishedSynagogue, so the pending lock is on none of their tasks.
        SynagogueEveningGameInProgressWithActiveAndPendingLock = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForGameInProgress.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.FourthExplorer],
            LongLockSettings,
            DateTime.UtcNow.AddHours(-3).AddMinutes(-1));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.Accept(WellKnownUsers.FourthExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.FourthExplorer],
            WellKnownUsers.FourthExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddHours(-2).AddMinutes(-50));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.LockPoint(
            WellKnownUsers.FourthExplorer, QuizSeed.PublishedSynagogue.Id, [WellKnownUsers.FourthExplorer], DateTime.UtcNow.AddHours(-2).AddMinutes(-40));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.LockPoint(
            WellKnownUsers.FourthExplorer, QuizSeed.PublishedFreedomSquare.Id, [WellKnownUsers.FourthExplorer], DateTime.UtcNow.AddMinutes(-10));
        SynagogueEveningGameInProgressWithActiveAndPendingLock.RecordPresence(WellKnownUsers.FourthExplorer, DateTime.UtcNow);

        // Like the game above, it is not the latest offer of any player. The quiz of its only lock, which lasts, no longer
        // exists.
        var deletedQuizId = Guid.NewGuid();
        SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForGameInProgress.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            LongLockSettings,
            DateTime.UtcNow.AddHours(-3).AddMinutes(-1));
        SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddHours(-3));
        SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            WellKnownUsers.SeventhExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(deletedQuizId, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddHours(-2).AddMinutes(-50));
        SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz.LockPoint(
            WellKnownUsers.SeventhExplorer, deletedQuizId, [WellKnownUsers.SeventhExplorer], DateTime.UtcNow.AddHours(-2).AddMinutes(-40));
        SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz.RecordPresence(WellKnownUsers.SeventhExplorer, DateTime.UtcNow);

        // The four games below are over their task phase. Their players are already in the game in progress above, and
        // ThirdExplorer, who accepts an offer in the tests, declined all four, so no seeded offer is blocked.
        // The task phase ended eight minutes ago, but no check has started the voting yet.
        SynagogueEveningGameWithEndedTaskPhase = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForGameWithEndedTaskPhase.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.ThirdExplorer],
            LongVotingSettings,
            DateTime.UtcNow.AddMinutes(-30));
        SynagogueEveningGameWithEndedTaskPhase.Decline(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameWithEndedTaskPhase.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameWithEndedTaskPhase.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameWithEndedTaskPhase.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameWithEndedTaskPhase.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameWithEndedTaskPhase.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            WellKnownUsers.SeventhExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddMinutes(-28));
        SynagogueEveningGameWithEndedTaskPhase.RecordPresence(WellKnownUsers.SeventhExplorer, DateTime.UtcNow);

        // The traitor is SeventhExplorer. Only EighthExplorer has not voted yet, so their vote is the last one.
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForGameInVoting.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.ThirdExplorer],
            LongVotingSettings,
            DateTime.UtcNow.AddMinutes(-30));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.Decline(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            WellKnownUsers.SeventhExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddMinutes(-28));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.RecordPresence(WellKnownUsers.SeventhExplorer, DateTime.UtcNow);
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.StartVotingIfDue(DateTime.UtcNow.AddMinutes(-7));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.CastVote(WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-6));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.CastVote(WellKnownUsers.SixthExplorer, WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-6));
        SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.CastVote(WellKnownUsers.SeventhExplorer, WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-6));

        // Two votes are missing, so the first of them does not finish the voting.
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForGameInVotingWithTwoVotesMissing.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.ThirdExplorer],
            LongVotingSettings,
            DateTime.UtcNow.AddMinutes(-30));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.Decline(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            WellKnownUsers.SeventhExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddMinutes(-28));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.RecordPresence(WellKnownUsers.SeventhExplorer, DateTime.UtcNow);
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.StartVotingIfDue(DateTime.UtcNow.AddMinutes(-7));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.CastVote(WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-6));
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.CastVote(WellKnownUsers.SixthExplorer, WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-6));

        // The team solved three of its six tasks, and the traitor, SeventhExplorer, got two votes against one for
        // SecondExplorer. SixthExplorer abstained, so the voting finished at its planned end. Both locks started in the
        // task phase: at the first only the traitor was in range, at the second SecondExplorer too.
        // When the first one started EighthExplorer was in range; for the second one nobody recorded that.
        SynagogueEveningGameFinishedWithTeamWinning = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForFinishedGame.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.ThirdExplorer],
            TraitorGameSettings.Default,
            DateTime.UtcNow.AddMinutes(-60));
        SynagogueEveningGameFinishedWithTeamWinning.Decline(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddMinutes(-59));
        SynagogueEveningGameFinishedWithTeamWinning.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-59));
        SynagogueEveningGameFinishedWithTeamWinning.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-59));
        SynagogueEveningGameFinishedWithTeamWinning.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-59));
        SynagogueEveningGameFinishedWithTeamWinning.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-59));
        SynagogueEveningGameFinishedWithTeamWinning.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            WellKnownUsers.SeventhExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddMinutes(-58));
        SynagogueEveningGameFinishedWithTeamWinning.LockPoint(
            WellKnownUsers.SeventhExplorer, QuizSeed.PublishedFreedomSquare.Id, [WellKnownUsers.SeventhExplorer], DateTime.UtcNow.AddMinutes(-56));
        SynagogueEveningGameFinishedWithTeamWinning.RecordPlayersAtLockStart(
            QuizSeed.PublishedFreedomSquare.Id, [WellKnownUsers.EighthExplorer], DateTime.UtcNow.AddMinutes(-54));
        SynagogueEveningGameFinishedWithTeamWinning.AnswerTask(
            WellKnownUsers.SecondExplorer, QuizSeed.RetiredSynagogueGarden.Id, new TraitorTaskAnswer(0, true), DateTime.UtcNow.AddMinutes(-50));
        SynagogueEveningGameFinishedWithTeamWinning.AnswerTask(
            WellKnownUsers.SecondExplorer, QuizSeed.PublishedSynagogue.Id, new TraitorTaskAnswer(0, true), DateTime.UtcNow.AddMinutes(-50));
        SynagogueEveningGameFinishedWithTeamWinning.AnswerTask(
            WellKnownUsers.SixthExplorer, QuizSeed.PublishedSynagogue.Id, new TraitorTaskAnswer(0, true), DateTime.UtcNow.AddMinutes(-50));
        SynagogueEveningGameFinishedWithTeamWinning.AnswerTask(
            WellKnownUsers.SixthExplorer, QuizSeed.PublishedFreedomSquare.Id, new TraitorTaskAnswer(1, false), DateTime.UtcNow.AddMinutes(-50));
        SynagogueEveningGameFinishedWithTeamWinning.LockPoint(
            WellKnownUsers.SeventhExplorer,
            QuizSeed.PublishedNameOfMaryChurch.Id,
            [WellKnownUsers.SeventhExplorer, WellKnownUsers.SecondExplorer],
            DateTime.UtcNow.AddMinutes(-48));
        SynagogueEveningGameFinishedWithTeamWinning.StartVotingIfDue(DateTime.UtcNow.AddMinutes(-37));
        SynagogueEveningGameFinishedWithTeamWinning.CastVote(WellKnownUsers.SecondExplorer, WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-36));
        SynagogueEveningGameFinishedWithTeamWinning.CastVote(WellKnownUsers.SeventhExplorer, WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-36));
        SynagogueEveningGameFinishedWithTeamWinning.CastVote(WellKnownUsers.EighthExplorer, WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-36));
        SynagogueEveningGameFinishedWithTeamWinning.FinishVotingIfDue(DateTime.UtcNow.AddMinutes(-30));

        // The last check of the traitor, SeventhExplorer, came five minutes ago, and no request has cancelled the game yet.
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForGameInVoting.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            LongVotingShortAbsenceSettings,
            DateTime.UtcNow.AddMinutes(-30));
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            WellKnownUsers.SeventhExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddMinutes(-28));
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.StartVotingIfDue(DateTime.UtcNow.AddMinutes(-7));
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.RecordPresence(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-5));

        // FifthExplorer left during the task phase, so only four of the five players are awaited in the voting. FifthExplorer
        // is in no other game, so this is their latest offer. They are left out of the solved run on purpose, like
        // FourthExplorer above. SecondExplorer has voted.
        SynagogueEveningGameInVotingThatFifthExplorerLeft = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            SocialChallengeRunSeed.SynagogueEveningSolvedForGameInVoting.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.FifthExplorer],
            LongVotingSettings,
            DateTime.UtcNow.AddMinutes(-30));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.Accept(WellKnownUsers.FifthExplorer, DateTime.UtcNow.AddMinutes(-29));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, WellKnownUsers.FifthExplorer],
            WellKnownUsers.SeventhExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddMinutes(-28));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.Leave(WellKnownUsers.FifthExplorer, DateTime.UtcNow.AddMinutes(-20));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.RecordPresence(WellKnownUsers.SeventhExplorer, DateTime.UtcNow);
        SynagogueEveningGameInVotingThatFifthExplorerLeft.StartVotingIfDue(DateTime.UtcNow.AddMinutes(-7));
        SynagogueEveningGameInVotingThatFifthExplorerLeft.CastVote(WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-6));

        // Its challenge no longer offers a Traitor game, so it has no row in the statistics. The traitor is
        // SecondExplorer, who has an account and so a name. SecondExplorer and EighthExplorer are left out of the solved
        // run on purpose, like FourthExplorer above.
        RiverbankGameCancelledWhenTheTraitorLeft = new(
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.Id,
            SocialChallengeRunSeed.RiverbankSolvedWithoutXpHistoryPlayer.Id,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            TraitorGameSettings.Default,
            DateTime.UtcNow.AddMinutes(-60));
        RiverbankGameCancelledWhenTheTraitorLeft.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-59));
        RiverbankGameCancelledWhenTheTraitorLeft.Accept(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-59));
        RiverbankGameCancelledWhenTheTraitorLeft.Accept(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-59));
        RiverbankGameCancelledWhenTheTraitorLeft.Accept(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-59));
        RiverbankGameCancelledWhenTheTraitorLeft.Start(
            [WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer],
            WellKnownUsers.SecondExplorer,
            [
                new TraitorTaskPoint(QuizSeed.RetiredSynagogueGarden.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedSynagogue.Id, [0]),
                new TraitorTaskPoint(QuizSeed.PublishedFreedomSquare.Id, [1, 0]),
                new TraitorTaskPoint(QuizSeed.PublishedNameOfMaryChurch.Id, [0])
            ],
            DateTime.UtcNow.AddMinutes(-58));
        RiverbankGameCancelledWhenTheTraitorLeft.Leave(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-57));

        // ThirdExplorer accepted; Explorer and SecondExplorer declined, which left only three possible confirmations.
        LibraryGatheringOfferFailedForLackOfPlayers = new(
            SocialChallengeSeed.PublishedLibraryGatheringOffersTraitor.Id,
            SocialChallengeRunSeed.LibraryGatheringSolvedForFailedOffer.Id,
            [WellKnownUsers.ThirdExplorer, WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer, WellKnownUsers.SeventhExplorer],
            TraitorGameSettings.Default,
            DateTime.UtcNow.AddMinutes(-10));
        LibraryGatheringOfferFailedForLackOfPlayers.Accept(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddMinutes(-9));
        LibraryGatheringOfferFailedForLackOfPlayers.Decline(WellKnownUsers.Explorer, DateTime.UtcNow.AddMinutes(-9));
        LibraryGatheringOfferFailedForLackOfPlayers.Decline(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-9));

        // Its end passed yesterday with two confirmations, but no request has closed it yet.
        LibraryGatheringOfferEndedYesterdayWithTwoConfirmations = new(
            SocialChallengeSeed.PublishedLibraryGatheringOffersTraitor.Id,
            SocialChallengeRunSeed.LibraryGatheringSolvedYesterdayForEndedOffer.Id,
            [WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer, WellKnownUsers.SixthExplorer],
            TraitorGameSettings.Default,
            DateTime.UtcNow.AddDays(-1));
        LibraryGatheringOfferEndedYesterdayWithTwoConfirmations.Accept(WellKnownUsers.Explorer, DateTime.UtcNow.AddDays(-1).AddMinutes(1));
        LibraryGatheringOfferEndedYesterdayWithTwoConfirmations.Accept(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddDays(-1).AddMinutes(1));
    }

    public static TraitorGame[] All =>
    [
        SynagogueEveningOfferAwaitingOnlyThirdExplorer, SynagogueEveningOfferAwaitingExplorerAndThirdExplorer, SynagogueEveningGameInProgressWithSecondExplorer,
        SynagogueEveningGameInProgressWithActiveAndPendingLock, SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz,
        SynagogueEveningGameWithEndedTaskPhase, SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer,
        SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer, SynagogueEveningGameFinishedWithTeamWinning,
        SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes, SynagogueEveningGameInVotingThatFifthExplorerLeft,
        RiverbankGameCancelledWhenTheTraitorLeft,
        LibraryGatheringOfferFailedForLackOfPlayers, LibraryGatheringOfferEndedYesterdayWithTwoConfirmations
    ];
}
