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
            Guid.Parse("00000000-0000-0000-0000-0000000000b1"),
            new DateTime(2026, 11, 9, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 9, 9, 30, 0, DateTimeKind.Utc));
        MarketVisitSolvedWithXpHistoryPlayer.Join(Guid.Parse("00000000-0000-0000-0000-0000000000b2"), new DateTime(2026, 11, 9, 8, 1, 0, DateTimeKind.Utc));
        MarketVisitSolvedWithXpHistoryPlayer.Join(Guid.Parse("00000000-0000-0000-0000-0000000000b3"), new DateTime(2026, 11, 9, 8, 2, 0, DateTimeKind.Utc));
        MarketVisitSolvedWithXpHistoryPlayer.Solve(
            SocialChallengeSeed.ArchivedMarketVisit.Xp,
            SocialChallengeSeed.ArchivedMarketVisit.RequiredParticipants,
            new DateTime(2026, 11, 9, 8, 3, 0, DateTimeKind.Utc));

        // Solved by two other players while the XP history player was not in the run.
        RiverbankSolvedWithoutXpHistoryPlayer = new(
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.Id,
            Guid.Parse("00000000-0000-0000-0000-0000000000b2"),
            new DateTime(2026, 11, 24, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 24, 11, 0, 0, DateTimeKind.Utc));
        RiverbankSolvedWithoutXpHistoryPlayer.Join(Guid.Parse("00000000-0000-0000-0000-0000000000b3"), new DateTime(2026, 11, 24, 9, 1, 0, DateTimeKind.Utc));
        RiverbankSolvedWithoutXpHistoryPlayer.Solve(
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.Xp,
            SocialChallengeSeed.RepublishedRiverbankWithMoreXp.RequiredParticipants,
            new DateTime(2026, 11, 24, 9, 2, 0, DateTimeKind.Utc));
    }

    public static SocialChallengeRun[] All =>
    [
        CathedralMeetupEndedYesterdayButStillActive, PromenadeWalkWithEnoughPlayersAwaitingCheck, RiverbankSolvedWithFortyXp, RiverbankActiveRunOfAnotherPlayer,
        MarketVisitSolvedWithXpHistoryPlayer, RiverbankSolvedWithoutXpHistoryPlayer
    ];
}
