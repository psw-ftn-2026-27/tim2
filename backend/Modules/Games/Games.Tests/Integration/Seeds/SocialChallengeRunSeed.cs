using Games.Domain.SocialChallengeRuns;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class SocialChallengeRunSeed
{
    public static readonly SocialChallengeRun CathedralMeetupEndedYesterdayButStillActive;
    public static readonly SocialChallengeRun PromenadeWalkWithEnoughPlayersAwaitingCheck;
    public static readonly SocialChallengeRun RiverbankSolvedWithFortyXp;
    public static readonly SocialChallengeRun RiverbankActiveRunOfAnotherPlayer;
    public static readonly SocialChallengeRun MarketVisitSolvedWithXpHistoryPlayer;
    public static readonly SocialChallengeRun RiverbankSolvedWithoutXpHistoryPlayer;
    public static readonly SocialChallengeRun SynagogueMeetupWithFourPlayersAwaitingCheck;
    public static readonly SocialChallengeRun QuayMeetupWithFourPlayersAwaitingCheck;
    public static readonly SocialChallengeRun SynagogueEveningSolvedForOfferAwaitingThirdExplorer;
    public static readonly SocialChallengeRun SynagogueEveningSolvedForOfferAwaitingExplorer;
    public static readonly SocialChallengeRun SynagogueEveningSolvedForGameInProgress;
    public static readonly SocialChallengeRun LibraryGatheringSolvedForFailedOffer;
    public static readonly SocialChallengeRun LibraryGatheringSolvedYesterdayForEndedOffer;

    static SocialChallengeRunSeed()
    {
        // Its end passed yesterday, but no check or activation has written the Expired status yet.
        CathedralMeetupEndedYesterdayButStillActive = new(
            SocialChallengeSeed.PublishedCathedralMeetupOpenNow.Id,
            WellKnownUsers.Explorer,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(-1).AddHours(1));
        CathedralMeetupEndedYesterdayButStillActive.Join(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddDays(-1).AddMinutes(5));

        // Explorer's last check lies an hour ahead, so the 20 s rule does not remove that player while the tests run.
        PromenadeWalkWithEnoughPlayersAwaitingCheck = new(
            SocialChallengeSeed.PublishedPromenadeWalkOpenNow.Id,
            WellKnownUsers.ThirdExplorer,
            DateTime.UtcNow,
            DateTime.UtcNow.AddHours(3));
        PromenadeWalkWithEnoughPlayersAwaitingCheck.Join(WellKnownUsers.Explorer, DateTime.UtcNow.AddHours(1));

        RiverbankSolvedWithFortyXp = new(
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.Id,
            WellKnownUsers.Explorer,
            new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 10, 11, 0, 0, DateTimeKind.Utc));
        RiverbankSolvedWithFortyXp.Join(WellKnownUsers.ThirdExplorer, new DateTime(2026, 11, 10, 9, 1, 0, DateTimeKind.Utc));
        RiverbankSolvedWithFortyXp.Solve(40, 2, new DateTime(2026, 11, 10, 9, 2, 0, DateTimeKind.Utc));

        // Started by a player who was not in the solved run, after Explorer and ThirdExplorer had solved the challenge.
        RiverbankActiveRunOfAnotherPlayer = new(
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.Id,
            WellKnownUsers.SecondExplorer,
            DateTime.UtcNow,
            DateTime.UtcNow.AddHours(3));

        // Solved by the XP history player and two other players before the challenge was archived.
        MarketVisitSolvedWithXpHistoryPlayer = new(
            SocialChallengeSeed.ArchivedMarketVisit.Id,
            WellKnownUsers.FourthExplorer,
            new DateTime(2026, 11, 9, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 9, 9, 30, 0, DateTimeKind.Utc));
        MarketVisitSolvedWithXpHistoryPlayer.Join(WellKnownUsers.SixthExplorer, new DateTime(2026, 11, 9, 8, 1, 0, DateTimeKind.Utc));
        MarketVisitSolvedWithXpHistoryPlayer.Join(WellKnownUsers.SeventhExplorer, new DateTime(2026, 11, 9, 8, 2, 0, DateTimeKind.Utc));
        MarketVisitSolvedWithXpHistoryPlayer.Solve(
            SocialChallengeSeed.ArchivedMarketVisit.Xp,
            SocialChallengeSeed.ArchivedMarketVisit.RequiredParticipants,
            new DateTime(2026, 11, 9, 8, 3, 0, DateTimeKind.Utc));

        // Solved by two other players while the XP history player was not in the run.
        RiverbankSolvedWithoutXpHistoryPlayer = new(
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.Id,
            WellKnownUsers.SixthExplorer,
            new DateTime(2026, 11, 24, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 24, 11, 0, 0, DateTimeKind.Utc));
        RiverbankSolvedWithoutXpHistoryPlayer.Join(WellKnownUsers.SeventhExplorer, new DateTime(2026, 11, 24, 9, 1, 0, DateTimeKind.Utc));
        RiverbankSolvedWithoutXpHistoryPlayer.Solve(
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.Xp,
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.RequiredParticipants,
            new DateTime(2026, 11, 24, 9, 2, 0, DateTimeKind.Utc));

        // The other players' last checks lie an hour ahead, so the 20 s rule does not remove them while the tests run.
        SynagogueMeetupWithFourPlayersAwaitingCheck = new(
            SocialChallengeSeed.PublishedSynagogueMeetupOffersTraitor.Id,
            WellKnownUsers.ThirdExplorer,
            DateTime.UtcNow,
            DateTime.UtcNow.AddHours(3));
        SynagogueMeetupWithFourPlayersAwaitingCheck.Join(WellKnownUsers.Explorer, DateTime.UtcNow.AddHours(1));
        SynagogueMeetupWithFourPlayersAwaitingCheck.Join(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddHours(1));
        SynagogueMeetupWithFourPlayersAwaitingCheck.Join(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddHours(1));

        QuayMeetupWithFourPlayersAwaitingCheck = new(
            SocialChallengeSeed.PublishedQuayMeetupOffersTraitorWithoutQuizzesAround.Id,
            WellKnownUsers.Explorer,
            DateTime.UtcNow,
            DateTime.UtcNow.AddHours(3));
        QuayMeetupWithFourPlayersAwaitingCheck.Join(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddHours(1));
        QuayMeetupWithFourPlayersAwaitingCheck.Join(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddHours(1));
        QuayMeetupWithFourPlayersAwaitingCheck.Join(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddHours(1));

        // The solved runs below are the runs of the seeded Traitor games, one run per game.
        SynagogueEveningSolvedForOfferAwaitingThirdExplorer = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            WellKnownUsers.ThirdExplorer,
            DateTime.UtcNow.AddMinutes(-10),
            DateTime.UtcNow.AddHours(1));
        SynagogueEveningSolvedForOfferAwaitingThirdExplorer.Join(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-9));
        SynagogueEveningSolvedForOfferAwaitingThirdExplorer.Join(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-9));
        SynagogueEveningSolvedForOfferAwaitingThirdExplorer.Join(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-9));
        SynagogueEveningSolvedForOfferAwaitingThirdExplorer.Solve(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Xp,
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.RequiredParticipants,
            DateTime.UtcNow.AddMinutes(-8));

        SynagogueEveningSolvedForOfferAwaitingExplorer = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            WellKnownUsers.Explorer,
            DateTime.UtcNow.AddMinutes(-10),
            DateTime.UtcNow.AddHours(1));
        SynagogueEveningSolvedForOfferAwaitingExplorer.Join(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddMinutes(-9));
        SynagogueEveningSolvedForOfferAwaitingExplorer.Join(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-9));
        SynagogueEveningSolvedForOfferAwaitingExplorer.Join(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-9));
        SynagogueEveningSolvedForOfferAwaitingExplorer.Join(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-9));
        SynagogueEveningSolvedForOfferAwaitingExplorer.Solve(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Xp,
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.RequiredParticipants,
            DateTime.UtcNow.AddMinutes(-8));

        SynagogueEveningSolvedForGameInProgress = new(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id,
            WellKnownUsers.SecondExplorer,
            DateTime.UtcNow.AddMinutes(-20),
            DateTime.UtcNow.AddHours(1));
        SynagogueEveningSolvedForGameInProgress.Join(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-19));
        SynagogueEveningSolvedForGameInProgress.Join(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-19));
        SynagogueEveningSolvedForGameInProgress.Join(WellKnownUsers.EighthExplorer, DateTime.UtcNow.AddMinutes(-19));
        SynagogueEveningSolvedForGameInProgress.Solve(
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Xp,
            SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.RequiredParticipants,
            DateTime.UtcNow.AddMinutes(-18));

        LibraryGatheringSolvedForFailedOffer = new(
            SocialChallengeSeed.PublishedLibraryGatheringOffersTraitor.Id,
            WellKnownUsers.ThirdExplorer,
            DateTime.UtcNow.AddMinutes(-15),
            DateTime.UtcNow.AddHours(1));
        LibraryGatheringSolvedForFailedOffer.Join(WellKnownUsers.Explorer, DateTime.UtcNow.AddMinutes(-14));
        LibraryGatheringSolvedForFailedOffer.Join(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddMinutes(-14));
        LibraryGatheringSolvedForFailedOffer.Join(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddMinutes(-14));
        LibraryGatheringSolvedForFailedOffer.Join(WellKnownUsers.SeventhExplorer, DateTime.UtcNow.AddMinutes(-14));
        LibraryGatheringSolvedForFailedOffer.Solve(
            SocialChallengeSeed.PublishedLibraryGatheringOffersTraitor.Xp,
            SocialChallengeSeed.PublishedLibraryGatheringOffersTraitor.RequiredParticipants,
            DateTime.UtcNow.AddMinutes(-10));

        LibraryGatheringSolvedYesterdayForEndedOffer = new(
            SocialChallengeSeed.PublishedLibraryGatheringOffersTraitor.Id,
            WellKnownUsers.Explorer,
            DateTime.UtcNow.AddDays(-1).AddMinutes(-5),
            DateTime.UtcNow.AddDays(-1).AddHours(1));
        LibraryGatheringSolvedYesterdayForEndedOffer.Join(WellKnownUsers.SecondExplorer, DateTime.UtcNow.AddDays(-1).AddMinutes(-4));
        LibraryGatheringSolvedYesterdayForEndedOffer.Join(WellKnownUsers.ThirdExplorer, DateTime.UtcNow.AddDays(-1).AddMinutes(-4));
        LibraryGatheringSolvedYesterdayForEndedOffer.Join(WellKnownUsers.SixthExplorer, DateTime.UtcNow.AddDays(-1).AddMinutes(-4));
        LibraryGatheringSolvedYesterdayForEndedOffer.Solve(
            SocialChallengeSeed.PublishedLibraryGatheringOffersTraitor.Xp,
            SocialChallengeSeed.PublishedLibraryGatheringOffersTraitor.RequiredParticipants,
            DateTime.UtcNow.AddDays(-1));
    }

    public static SocialChallengeRun[] All =>
    [
        CathedralMeetupEndedYesterdayButStillActive, PromenadeWalkWithEnoughPlayersAwaitingCheck, RiverbankSolvedWithFortyXp, RiverbankActiveRunOfAnotherPlayer,
        MarketVisitSolvedWithXpHistoryPlayer, RiverbankSolvedWithoutXpHistoryPlayer, SynagogueMeetupWithFourPlayersAwaitingCheck,
        QuayMeetupWithFourPlayersAwaitingCheck, SynagogueEveningSolvedForOfferAwaitingThirdExplorer, SynagogueEveningSolvedForOfferAwaitingExplorer,
        SynagogueEveningSolvedForGameInProgress, LibraryGatheringSolvedForFailedOffer, LibraryGatheringSolvedYesterdayForEndedOffer
    ];
}
