using Games.Domain.TraitorGames;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class TraitorGameSeed
{
    // Offers and a task phase of three hours, so the offers and the game stay open while the tests run.
    private static readonly TraitorGameSettings LongSettings = new(
        TimeSpan.FromHours(3),
        TimeSpan.FromHours(3),
        TimeSpan.FromSeconds(60),
        TimeSpan.FromMinutes(2),
        2,
        TimeSpan.FromMinutes(3),
        500);

    public static readonly TraitorGame SynagogueEveningOfferAwaitingOnlyThirdExplorer;
    public static readonly TraitorGame SynagogueEveningOfferAwaitingExplorerAndThirdExplorer;
    public static readonly TraitorGame SynagogueEveningGameInProgressWithSecondExplorer;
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
        LibraryGatheringOfferFailedForLackOfPlayers, LibraryGatheringOfferEndedYesterdayWithTwoConfirmations
    ];
}
