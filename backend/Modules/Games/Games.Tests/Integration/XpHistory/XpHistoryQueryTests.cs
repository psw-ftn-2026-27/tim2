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

    // The club that solved it does not exist any more, but the XP stays with the player.
    [Fact]
    public async Task Challenge_solved_in_a_peak_conquest_is_in_the_history_as_a_social_challenge_with_its_name()
    {
        var client = Factory.CreateClientFor(XpHistoryPlayer, "explorer");
        var challenge = PeakConquestSeed.RetiredWithChallengeSolvedInNovember.Challenges[0];
        var solved = PeakConquestRegistrationSeed.DeletedClubWithChallengeSolvedInNovember.SolvedAttempt(challenge.Id)!;

        var history = await client.GetFromJsonAsync<XpHistoryDto>("/api/games/xp-history?pageSize=100", JsonOptions);

        history!.Gains.Items.Should().ContainEquivalentOf(new XpGainDto(
            ChallengeType.SocialChallenge,
            challenge.Content.Name,
            challenge.Content.Xp,
            solved.SolvedAt!.Value));
    }

    [Fact]
    public async Task Player_without_gains_has_zero_total_xp_and_an_empty_history()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");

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

    // The XP history player's seeded solutions that brought XP, from the newest. The XP of a social challenge run goes to every player in it.
    private static List<XpGainDto> ExpectedGains()
    {
        var quizGains = QuizAttemptSeed.All
            .Where(attempt => attempt.PlayerId == XpHistoryPlayer && attempt.EarnedXp > 0)
            .Select(attempt => new XpGainDto(
                ChallengeType.Quiz,
                QuizSeed.All.FirstOrDefault(quiz => quiz.Id == attempt.QuizId)?.Name,
                attempt.EarnedXp!.Value,
                attempt.SolvedAt!.Value));
        var locationChallengeGains = LocationChallengeAttemptSeed.All
            .Where(attempt => attempt.PlayerId == XpHistoryPlayer && attempt.EarnedXp > 0)
            .Select(attempt => new XpGainDto(
                ChallengeType.LocationChallenge,
                LocationChallengeSeed.All.FirstOrDefault(challenge => challenge.Id == attempt.ChallengeId)?.Name,
                attempt.EarnedXp!.Value,
                attempt.SolvedAt!.Value));
        var socialChallengeGains = SocialChallengeRunSeed.All
            .Where(run => run.Participants.Any(participant => participant.PlayerId == XpHistoryPlayer) && run.EarnedXp > 0)
            .Select(run => new XpGainDto(
                ChallengeType.SocialChallenge,
                SocialChallengeSeed.All.FirstOrDefault(challenge => challenge.Id == run.ChallengeId)?.Name,
                run.EarnedXp!.Value,
                run.SolvedAt!.Value));
        var peakChallengeGains = PeakConquestRegistrationSeed.All
            .SelectMany(registration => registration.Attempts)
            .Where(attempt => attempt.Participants.Any(participant => participant.PlayerId == XpHistoryPlayer && participant.EarnedXp > 0))
            .Select(attempt => new XpGainDto(
                ChallengeType.SocialChallenge,
                PeakConquestSeed.All.SelectMany(conquest => conquest.Challenges).Single(challenge => challenge.Id == attempt.ChallengeId).Content.Name,
                attempt.Participants.Single(participant => participant.PlayerId == XpHistoryPlayer).EarnedXp!.Value,
                attempt.SolvedAt!.Value));
        var treasureHuntGains = TreasureHuntAttemptSeed.All
            .Where(attempt => attempt.PlayerId == XpHistoryPlayer && attempt.AwardedXp > 0)
            .Select(attempt => new XpGainDto(
                ChallengeType.TreasureHunt,
                TreasureHuntSeed.All.FirstOrDefault(treasureHunt => treasureHunt.Id == attempt.TreasureHuntId)?.Name,
                attempt.AwardedXp!.Value,
                attempt.CompletedAt!.Value));

        return quizGains
            .Concat(locationChallengeGains)
            .Concat(socialChallengeGains)
            .Concat(peakChallengeGains)
            .Concat(treasureHuntGains)
            .OrderByDescending(gain => gain.EarnedAt)
            .ToList();
    }
}
