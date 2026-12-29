namespace Games.Tests.Integration.Seeds;

internal static class GamesSeed
{
    public static object[] All => [.. SocialChallengeSeed.All, .. QuizSeed.All, .. LocationChallengeSeed.All, .. QuizAttemptSeed.All, .. LocationChallengeAttemptSeed.All, .. SocialChallengeRunSeed.All, .. TreasureHuntSeed.All, .. TreasureHuntAttemptSeed.All, .. PersonalGoalSeed.All, .. TreasureHuntBadgeSeed.All, .. TraitorGameSeed.All, .. PeakConquestSeed.All, .. PeakConquestRegistrationSeed.All];
}
