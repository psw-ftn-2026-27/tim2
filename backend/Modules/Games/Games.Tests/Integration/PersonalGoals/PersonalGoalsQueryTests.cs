using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PersonalGoals;
using Games.Domain.PersonalGoals;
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

    // The active goals and the expired goal of the other player are left out. The quizzes goal shows that the gains
    // reached the calculation, because without them it would have expired too.
    [Fact]
    public async Task Player_sees_exactly_their_ended_goals_from_the_most_recently_ended_with_statistics_over_them()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");

        var history = await client.GetFromJsonAsync<PersonalGoalHistoryDto>("/api/games/personal-goals/history", JsonOptions);

        history!.Goals.Items.Should().BeEquivalentTo(ExpectedEndedGoals(), options => options.ComparingRecordsByMembers().WithStrictOrdering());
        history.Goals.TotalCount.Should().Be(ExpectedEndedGoals().Count);
        history.Statistics.Single(statistics => statistics.Type == GoalType.SolveQuizzes).CompletionRate.Should().Be(1);
        history.Statistics.Single(statistics => statistics.Type == GoalType.SolveSocialChallenges).CompletionRate.Should().Be(0);
    }

    // The goal counts the market visit run and the challenge solved in a peak conquest.
    [Fact]
    public async Task Challenge_solved_in_a_peak_conquest_counts_towards_the_goal_of_solving_social_challenges()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");
        var goal = PersonalGoalSeed.XpHistoryPlayersSocialChallengesExpiredAtTheEndOfNovember;

        var history = await client.GetFromJsonAsync<PersonalGoalHistoryDto>("/api/games/personal-goals/history", JsonOptions);

        history!.Goals.Items.Single(ended => ended.Id == goal.Id).Progress.Should().Be(2);
    }

    // The statistics still count the expired social challenges goal, which is only on the first page.
    [Fact]
    public async Task Second_small_page_continues_the_ended_goals_and_the_statistics_and_count_cover_all_ended_goals()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");

        var history = await client.GetFromJsonAsync<PersonalGoalHistoryDto>("/api/games/personal-goals/history?page=2&pageSize=1", JsonOptions);

        history!.Goals.Items.Should().BeEquivalentTo(ExpectedEndedGoals().Skip(1).Take(1), options => options.ComparingRecordsByMembers().WithStrictOrdering());
        history.Goals.TotalCount.Should().Be(ExpectedEndedGoals().Count);
        history.Statistics.Single(statistics => statistics.Type == GoalType.SolveQuizzes).CompletionRate.Should().Be(1);
        history.Statistics.Single(statistics => statistics.Type == GoalType.SolveSocialChallenges).CompletionRate.Should().Be(0);
    }

    [Fact]
    public async Task Player_without_goals_has_an_empty_history_and_statistics_without_values()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");

        var history = await client.GetFromJsonAsync<PersonalGoalHistoryDto>("/api/games/personal-goals/history", JsonOptions);

        history!.Goals.Items.Should().BeEmpty();
        history.Goals.TotalCount.Should().Be(0);
        history.Statistics.Should().OnlyContain(statistics => statistics.CompletionRate == null && statistics.AverageCompletionDuration == null);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_goal_history()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/games/personal-goals/history");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_a_goal_history()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/games/personal-goals/history");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // From the most recently ended: the social challenges goal ended at its deadline at the end of November, and the
    // quizzes goal at the deleted quiz solved on 18 November, the first quiz gain after the goal was set. The synagogue
    // quiz on 20 November counts towards the progress too.
    private static List<EndedPersonalGoalDto> ExpectedEndedGoals()
    {
        var socialChallenges = PersonalGoalSeed.XpHistoryPlayersSocialChallengesExpiredAtTheEndOfNovember;
        var quizzes = PersonalGoalSeed.XpHistoryPlayersQuizzesCompletedByTheDeletedQuiz;

        return
        [
            new(socialChallenges.Id, socialChallenges.Type, socialChallenges.TargetValue, 2, socialChallenges.Deadline, GoalState.Expired, null),
            new(quizzes.Id, quizzes.Type, quizzes.TargetValue, 2, quizzes.Deadline, GoalState.Completed,
                QuizAttemptSeed.XpHistoryPlayersDeletedQuizSolvedWithOneOfOne.SolvedAt)
        ];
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
            + PeakConquestSeed.RetiredWithChallengeSolvedInNovember.Challenges[0].Content.Xp
            + TreasureHuntAttemptSeed.XpHistoryPlayersCompletedFortress.AwardedXp!.Value;
    }
}
