using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Challenges;
using Games.Application.XpHistory;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.XpHistory;

public class XpHistoryQueryTests : BaseIntegrationTest
{
    private static readonly Guid XpHistoryPlayer = QuizAttemptSeed.XpHistoryPlayersSynagogueSolvedWithOneOfOne.PlayerId;

    public XpHistoryQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Player_sees_exactly_the_solutions_that_brought_them_xp_from_the_newest()
    {
        var client = Factory.CreateClientFor(XpHistoryPlayer, "explorer");

        var history = await client.GetFromJsonAsync<XpHistoryDto>("/api/games/xp-history?pageSize=100", JsonOptions);

        history!.Gains.Items.Should().BeEquivalentTo(ExpectedGains(), options => options.ComparingRecordsByMembers().WithStrictOrdering());
    }

    [Fact]
    public async Task Second_small_page_continues_the_gains_and_the_total_xp_and_count_cover_all_gains()
    {
        var client = Factory.CreateClientFor(XpHistoryPlayer, "explorer");
        var expected = ExpectedGains();

        var history = await client.GetFromJsonAsync<XpHistoryDto>("/api/games/xp-history?page=2&pageSize=2", JsonOptions);

        history!.TotalXp.Should().Be(expected.Sum(gain => gain.Xp));
        history.Gains.TotalCount.Should().Be(expected.Count);
        history.Gains.Items.Should().BeEquivalentTo(expected.Skip(2).Take(2), options => options.ComparingRecordsByMembers().WithStrictOrdering());
    }

    [Fact]
    public async Task Gain_from_a_deleted_quiz_stays_in_the_history_and_in_the_total_xp_without_a_name()
    {
        var client = Factory.CreateClientFor(XpHistoryPlayer, "explorer");
        var deletedQuizAttempt = QuizAttemptSeed.XpHistoryPlayersDeletedQuizSolvedWithOneOfOne;

        var history = await client.GetFromJsonAsync<XpHistoryDto>("/api/games/xp-history?pageSize=100", JsonOptions);

        history!.Gains.Items.Should().ContainEquivalentOf(new XpGainDto(
            ChallengeType.Quiz,
            null,
            deletedQuizAttempt.EarnedXp!.Value,
            deletedQuizAttempt.SolvedAt!.Value));
        history.TotalXp.Should().Be(ExpectedGains().Sum(gain => gain.Xp));
    }

    [Fact]
    public async Task Player_without_gains_has_zero_total_xp_and_an_empty_history()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        var history = await client.GetFromJsonAsync<XpHistoryDto>("/api/games/xp-history", JsonOptions);

        history!.TotalXp.Should().Be(0);
        history.Gains.Items.Should().BeEmpty();
        history.Gains.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_an_xp_history()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/games/xp-history");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_an_xp_history()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/games/xp-history");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // The XP history player's solutions that brought XP, from the newest. The quiz solved with 0 XP, the unfinished
    // location challenge and treasure hunt attempts, the run without the player and the other players' attempts are left out.
    private static List<XpGainDto> ExpectedGains()
    {
        var synagogueQuiz = QuizAttemptSeed.XpHistoryPlayersSynagogueSolvedWithOneOfOne;
        var deletedQuiz = QuizAttemptSeed.XpHistoryPlayersDeletedQuizSolvedWithOneOfOne;
        var courtyardFirstRound = LocationChallengeAttemptSeed.XpHistoryPlayersSynagogueCourtyardSolvedInFirstRound;
        var courtyardSecondRound = LocationChallengeAttemptSeed.XpHistoryPlayersSynagogueCourtyardSolvedInSecondRound;
        var archivedCathedral = LocationChallengeAttemptSeed.XpHistoryPlayersCathedralSolvedBeforeItWasArchived;
        var marketVisitRun = SocialChallengeRunSeed.MarketVisitSolvedWithXpHistoryPlayer;
        var fortress = TreasureHuntAttemptSeed.XpHistoryPlayersCompletedFortress;

        return new List<XpGainDto>
        {
            new(ChallengeType.Quiz, QuizSeed.PublishedSynagogue.Name, synagogueQuiz.EarnedXp!.Value, synagogueQuiz.SolvedAt!.Value),
            new(ChallengeType.Quiz, null, deletedQuiz.EarnedXp!.Value, deletedQuiz.SolvedAt!.Value),
            new(ChallengeType.LocationChallenge, LocationChallengeSeed.RepublishedSynagogueCourtyardInSecondRound.Name, courtyardFirstRound.EarnedXp!.Value, courtyardFirstRound.SolvedAt!.Value),
            new(ChallengeType.LocationChallenge, LocationChallengeSeed.RepublishedSynagogueCourtyardInSecondRound.Name, courtyardSecondRound.EarnedXp!.Value, courtyardSecondRound.SolvedAt!.Value),
            new(ChallengeType.LocationChallenge, LocationChallengeSeed.ArchivedCathedralInSecondRoundSolvedInFirstRound.Name, archivedCathedral.EarnedXp!.Value, archivedCathedral.SolvedAt!.Value),
            new(ChallengeType.SocialChallenge, SocialChallengeSeed.ArchivedMarketVisit.Name, marketVisitRun.EarnedXp!.Value, marketVisitRun.SolvedAt!.Value),
            new(ChallengeType.TreasureHunt, TreasureHuntSeed.PublishedFortress.Name, fortress.AwardedXp!.Value, fortress.CompletedAt!.Value)
        }
            .OrderByDescending(gain => gain.EarnedAt)
            .ToList();
    }
}
