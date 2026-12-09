using Games.Domain.PersonalGoals;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

// The goals of the XP history player are measured against that player's seeded gains, all of them in November 2026.
// A deadline meant to be in the future is relative to the day the tests run, and is a whole day, so it is read back
// from the database exactly as seeded.
internal static class PersonalGoalSeed
{
    public static readonly PersonalGoal XpHistoryPlayersCollectXpSetBeforeAllGains;
    public static readonly PersonalGoal XpHistoryPlayersLocationChallengesSetAfterTheCathedral;
    public static readonly PersonalGoal XpHistoryPlayersQuizzesCompletedByTheDeletedQuiz;
    public static readonly PersonalGoal XpHistoryPlayersSocialChallengesExpiredAtTheEndOfNovember;
    public static readonly PersonalGoal OtherPlayersActiveCollectXp;
    public static readonly PersonalGoal OtherPlayersTreasureHuntsExpiredInNovember;
    public static readonly PersonalGoal FullPlayersCollectXp;
    public static readonly PersonalGoal FullPlayersQuizzes;
    public static readonly PersonalGoal FullPlayersLocationChallenges;
    public static readonly PersonalGoal FullPlayersSocialChallenges;
    public static readonly PersonalGoal FullPlayersTreasureHunts;

    static PersonalGoalSeed()
    {
        // Set before every gain of the XP history player, so its progress is the player's whole XP history.
        XpHistoryPlayersCollectXpSetBeforeAllGains = new(
            WellKnownUsers.FourthExplorer,
            GoalType.CollectXp,
            5000,
            DateTime.UtcNow.Date.AddDays(30),
            new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc));

        // Set after the first round of the courtyard and the cathedral were solved, so only the second round counts.
        XpHistoryPlayersLocationChallengesSetAfterTheCathedral = new(
            WellKnownUsers.FourthExplorer,
            GoalType.SolveLocationChallenges,
            10,
            DateTime.UtcNow.Date.AddDays(20),
            new DateTime(2026, 11, 12, 16, 0, 0, DateTimeKind.Utc));

        // The deleted quiz solved on 18 November, the first quiz gain after the goal was set, reached the target value of one quiz.
        XpHistoryPlayersQuizzesCompletedByTheDeletedQuiz = new(
            WellKnownUsers.FourthExplorer,
            GoalType.SolveQuizzes,
            1,
            DateTime.UtcNow.Date.AddDays(30),
            new DateTime(2026, 11, 15, 8, 0, 0, DateTimeKind.Utc));

        // Only the market visit run counts towards it, so it was not completed before its deadline passed.
        XpHistoryPlayersSocialChallengesExpiredAtTheEndOfNovember = new(
            WellKnownUsers.FourthExplorer,
            GoalType.SolveSocialChallenges,
            5,
            new DateTime(2026, 11, 30, 23, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc));

        OtherPlayersActiveCollectXp = new(
            Guid.Parse("00000000-0000-0000-0000-0000000000b2"),
            GoalType.CollectXp,
            5000,
            DateTime.UtcNow.Date.AddDays(30),
            new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc));

        // The other player completed no treasure hunt, so the goal expired, and the goal history player must not see it.
        OtherPlayersTreasureHuntsExpiredInNovember = new(
            Guid.Parse("00000000-0000-0000-0000-0000000000b2"),
            GoalType.CompleteTreasureHunts,
            1,
            new DateTime(2026, 11, 25, 22, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc));

        // The full player has five active goals and no gains, so a sixth goal is refused.
        FullPlayersCollectXp = new(Guid.Parse("00000000-0000-0000-0000-0000000000d1"), GoalType.CollectXp, 500, DateTime.UtcNow.Date.AddDays(10), new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
        FullPlayersQuizzes = new(Guid.Parse("00000000-0000-0000-0000-0000000000d1"), GoalType.SolveQuizzes, 3, DateTime.UtcNow.Date.AddDays(10), new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
        FullPlayersLocationChallenges = new(Guid.Parse("00000000-0000-0000-0000-0000000000d1"), GoalType.SolveLocationChallenges, 3, DateTime.UtcNow.Date.AddDays(10), new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
        FullPlayersSocialChallenges = new(Guid.Parse("00000000-0000-0000-0000-0000000000d1"), GoalType.SolveSocialChallenges, 3, DateTime.UtcNow.Date.AddDays(10), new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
        FullPlayersTreasureHunts = new(Guid.Parse("00000000-0000-0000-0000-0000000000d1"), GoalType.CompleteTreasureHunts, 3, DateTime.UtcNow.Date.AddDays(10), new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
    }

    public static PersonalGoal[] All =>
    [
        XpHistoryPlayersCollectXpSetBeforeAllGains, XpHistoryPlayersLocationChallengesSetAfterTheCathedral, XpHistoryPlayersQuizzesCompletedByTheDeletedQuiz,
        XpHistoryPlayersSocialChallengesExpiredAtTheEndOfNovember, OtherPlayersActiveCollectXp, OtherPlayersTreasureHuntsExpiredInNovember,
        FullPlayersCollectXp, FullPlayersQuizzes, FullPlayersLocationChallenges, FullPlayersSocialChallenges, FullPlayersTreasureHunts
    ];
}
