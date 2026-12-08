using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PersonalGoals;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PersonalGoals;

public class PersonalGoalsQueryTests : BaseIntegrationTest
{
    private static readonly Guid GoalPlayer = PersonalGoalSeed.XpHistoryPlayersCollectXpSetBeforeAllGains.PlayerId;

    public PersonalGoalsQueryTests(GamesApiFactory factory) : base(factory) { }

    // The completed quizzes goal, the expired social challenges goal and the other players' goals are left out.
    [Fact]
    public async Task Player_sees_exactly_their_active_goals_with_the_progress_of_their_gains_and_can_set_a_new_goal()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");

        var activeGoals = await client.GetFromJsonAsync<ActivePersonalGoalsDto>("/api/games/personal-goals/active", JsonOptions);

        activeGoals!.Goals.Should().BeEquivalentTo(ExpectedGoals(), options => options.ComparingRecordsByMembers());
        activeGoals.CanSetGoal.Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_active_goals()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/games/personal-goals/active");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_active_goals()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/games/personal-goals/active");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static List<PersonalGoalDto> ExpectedGoals()
    {
        var collectXp = PersonalGoalSeed.XpHistoryPlayersCollectXpSetBeforeAllGains;
        var locationChallenges = PersonalGoalSeed.XpHistoryPlayersLocationChallengesSetAfterTheCathedral;

        return
        [
            new(collectXp.Id, collectXp.Type, collectXp.TargetValue, ExpectedCollectedXp(), collectXp.Deadline),
            // Only the second round of the courtyard was solved after the goal was set.
            new(locationChallenges.Id, locationChallenges.Type, locationChallenges.TargetValue, 1, locationChallenges.Deadline)
        ];
    }

    // The goal was set before every gain, so it collected the same XP as the XP history shows: the gains that brought
    // XP, without the quiz solved with 0 XP, the unfinished attempts and the run the player was not in.
    private static int ExpectedCollectedXp()
    {
        return QuizAttemptSeed.XpHistoryPlayersSynagogueSolvedWithOneOfOne.EarnedXp!.Value
            + QuizAttemptSeed.XpHistoryPlayersDeletedQuizSolvedWithOneOfOne.EarnedXp!.Value
            + LocationChallengeAttemptSeed.XpHistoryPlayersSynagogueCourtyardSolvedInFirstRound.EarnedXp!.Value
            + LocationChallengeAttemptSeed.XpHistoryPlayersSynagogueCourtyardSolvedInSecondRound.EarnedXp!.Value
            + LocationChallengeAttemptSeed.XpHistoryPlayersCathedralSolvedBeforeItWasArchived.EarnedXp!.Value
            + SocialChallengeRunSeed.MarketVisitSolvedWithXpHistoryPlayer.EarnedXp!.Value
            + TreasureHuntAttemptSeed.XpHistoryPlayersCompletedFortress.AwardedXp!.Value;
    }
}
