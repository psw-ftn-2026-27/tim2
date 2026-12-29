using System.Net;
using FluentAssertions;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.TraitorGames;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.SocialChallengeSolving;

public class SocialChallengeSolvingCommandTests : BaseIntegrationTest
{
    public SocialChallengeSolvingCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Player_in_range_activates_a_social_challenge_and_is_written_into_its_active_run()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var challenge = SocialChallengeSeed.PublishedSquareGatheringOpenNow;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var runCountBefore = arrangeContext.SocialChallengeRuns.Count();

        var response = await client.PostAsync($"/api/games/challenges/{challenge.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallengeRuns.Count().Should().Be(runCountBefore + 1);
        var stored = assertContext.SocialChallengeRuns.Single(run => run.ChallengeId == challenge.Id);
        stored.Status.Should().Be(SocialChallengeRunStatus.Active);
        stored.Participants.Select(participant => participant.PlayerId).Should().Equal(WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public async Task Activating_without_a_saved_position_is_rejected_and_no_run_is_created()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var challenge = SocialChallengeSeed.PublishedSquareGatheringOpenNow;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var runCountBefore = arrangeContext.SocialChallengeRuns.Count();

        var response = await client.PostAsync($"/api/games/challenges/{challenge.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallengeRuns.Count().Should().Be(runCountBefore);
        assertContext.SocialChallengeRuns.Should().NotContain(run => run.ChallengeId == challenge.Id);
    }

    [Fact]
    public async Task Activating_from_outside_the_range_is_rejected_and_no_run_is_created()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var challenge = SocialChallengeSeed.PublishedSquareGatheringOpenNow;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var runCountBefore = arrangeContext.SocialChallengeRuns.Count();

        var response = await client.PostAsync($"/api/games/challenges/{challenge.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallengeRuns.Count().Should().Be(runCountBefore);
        assertContext.SocialChallengeRuns.Should().NotContain(run => run.ChallengeId == challenge.Id);
    }

    [Fact]
    public async Task Activating_while_an_ended_run_is_still_active_closes_the_old_run_and_stores_a_new_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var endedRun = SocialChallengeRunSeed.CathedralMeetupEndedYesterdayButStillActive;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var runCountBefore = arrangeContext.SocialChallengeRuns.Count();

        var response = await client.PostAsync($"/api/games/challenges/{endedRun.ChallengeId}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallengeRuns.Count().Should().Be(runCountBefore + 1);
        assertContext.SocialChallengeRuns.Single(run => run.Id == endedRun.Id).Status.Should().Be(SocialChallengeRunStatus.Expired);
        var newRun = assertContext.SocialChallengeRuns.Single(run => run.ChallengeId == endedRun.ChallengeId && run.Id != endedRun.Id);
        newRun.Status.Should().Be(SocialChallengeRunStatus.Active);
        newRun.Participants.Select(participant => participant.PlayerId).Should().Equal(WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public async Task Anonymous_user_cannot_activate_a_social_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/challenges/{SocialChallengeSeed.PublishedSquareGatheringOpenNow.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_activate_a_social_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/challenges/{SocialChallengeSeed.PublishedSquareGatheringOpenNow.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Check_that_completes_the_number_of_players_solves_the_run_and_the_solution_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = SocialChallengeRunSeed.PromenadeWalkWithEnoughPlayersAwaitingCheck;

        var response = await client.PostAsync($"/api/games/challenges/{seeded.ChallengeId}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.SocialChallengeRuns.Single(run => run.Id == seeded.Id);
        stored.Status.Should().Be(SocialChallengeRunStatus.Solved);
        stored.SolvedAt.Should().NotBeNull();
        stored.EarnedXp.Should().Be(SocialChallengeSeed.PublishedPromenadeWalkOpenNow.Xp);
        stored.Participants.Select(participant => participant.PlayerId).Should().BeEquivalentTo([WellKnownUsers.ThirdExplorer, WellKnownUsers.Explorer]);
    }

    [Fact]
    public async Task Check_that_solves_the_run_leaves_every_participant_a_notification_the_player_who_checked_included()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = SocialChallengeRunSeed.PromenadeWalkWithEnoughPlayersAwaitingCheck;
        var challenge = SocialChallengeSeed.PublishedPromenadeWalkOpenNow;
        var otherParticipantBefore = await NotificationsOfAsync(WellKnownUsers.Explorer);
        var checkingPlayerBefore = await NotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsync($"/api/games/challenges/{seeded.ChallengeId}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var receivedByOther = (await NotificationsOfAsync(WellKnownUsers.Explorer))
            .Where(notification => otherParticipantBefore.All(old => old.Id != notification.Id));
        var receivedByChecking = (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer))
            .Where(notification => checkingPlayerBefore.All(old => old.Id != notification.Id));
        foreach (var notification in new[] { receivedByOther.Should().ContainSingle().Subject, receivedByChecking.Should().ContainSingle().Subject })
        {
            notification.Should().BeEquivalentTo(new
            {
                Type = "Challenge",
                Title = "Social challenge solved",
                Link = $"/games/play/social/{challenge.Id}",
                IsRead = false,
            });
            notification.Text.Should().Contain(challenge.Name).And.Contain($"{challenge.Xp} XP");
        }
    }

    // Whichever check saves second either fails on the concurrency check (409), if both loaded the active run
    // before either saved, or finds the run already solved and changes nothing. Which of the two happens depends
    // on timing, so this test guards the outcome, a single notification, and not the concurrency token itself.
    [Fact]
    public async Task Two_simultaneous_checks_that_can_both_solve_the_run_notify_each_participant_once()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = SocialChallengeRunSeed.PromenadeWalkWithEnoughPlayersAwaitingCheck;
        var otherParticipantBefore = await NotificationsOfAsync(WellKnownUsers.Explorer);
        var checkingPlayerBefore = await NotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        var responses = await Task.WhenAll(
            client.PostAsync($"/api/games/challenges/{seeded.ChallengeId}/checks", null),
            client.PostAsync($"/api/games/challenges/{seeded.ChallengeId}/checks", null));

        responses.Select(response => response.StatusCode).Should().Contain(HttpStatusCode.NoContent)
            .And.OnlyContain(status => status == HttpStatusCode.NoContent || status == HttpStatusCode.Conflict);
        (await NotificationsOfAsync(WellKnownUsers.Explorer))
            .Where(notification => otherParticipantBefore.All(old => old.Id != notification.Id))
            .Should().ContainSingle();
        (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer))
            .Where(notification => checkingPlayerBefore.All(old => old.Id != notification.Id))
            .Should().ContainSingle();
    }

    [Fact]
    public async Task Check_that_solves_a_run_of_a_challenge_offering_a_traitor_game_writes_the_xp_and_an_offer_for_every_participant()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = SocialChallengeRunSeed.SynagogueMeetupWithFourPlayersAwaitingCheck;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var gameCountBefore = arrangeContext.TraitorGames.Count();

        var response = await client.PostAsync($"/api/games/challenges/{seeded.ChallengeId}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var storedRun = assertContext.SocialChallengeRuns.Single(run => run.Id == seeded.Id);
        storedRun.Status.Should().Be(SocialChallengeRunStatus.Solved);
        storedRun.EarnedXp.Should().Be(SocialChallengeSeed.PublishedSynagogueMeetupOffersTraitor.Xp);
        assertContext.TraitorGames.Count().Should().Be(gameCountBefore + 1);
        var offer = assertContext.TraitorGames.Single(game => game.RunId == seeded.Id);
        offer.Status.Should().Be(TraitorGameStatus.Offered);
        offer.ChallengeId.Should().Be(seeded.ChallengeId);
        offer.Players.Select(player => player.PlayerId).Should().BeEquivalentTo(storedRun.Participants.Select(participant => participant.PlayerId));
        offer.Players.Should().OnlyContain(player => player.Response == TraitorGameResponse.Pending);
    }

    [Fact]
    public async Task Check_that_solves_a_run_without_enough_quizzes_around_writes_the_xp_and_no_offer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = SocialChallengeRunSeed.QuayMeetupWithFourPlayersAwaitingCheck;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var gameCountBefore = arrangeContext.TraitorGames.Count();

        var response = await client.PostAsync($"/api/games/challenges/{seeded.ChallengeId}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var storedRun = assertContext.SocialChallengeRuns.Single(run => run.Id == seeded.Id);
        storedRun.Status.Should().Be(SocialChallengeRunStatus.Solved);
        storedRun.EarnedXp.Should().Be(SocialChallengeSeed.PublishedQuayMeetupOffersTraitorWithoutQuizzesAround.Xp);
        assertContext.TraitorGames.Count().Should().Be(gameCountBefore);
        assertContext.TraitorGames.Should().NotContain(game => game.RunId == seeded.Id);
    }

    [Fact]
    public async Task Check_by_a_player_who_solved_the_challenge_leaves_a_later_run_of_other_players_untouched()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var laterRun = SocialChallengeRunSeed.RiverbankActiveRunOfAnotherPlayer;

        var response = await client.PostAsync($"/api/games/challenges/{laterRun.ChallengeId}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.SocialChallengeRuns.Single(run => run.Id == laterRun.Id);
        stored.Status.Should().Be(SocialChallengeRunStatus.Active);
        stored.Participants.Select(participant => participant.PlayerId).Should().Equal(WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Check_by_a_player_who_is_not_in_the_run_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = SocialChallengeRunSeed.PromenadeWalkWithEnoughPlayersAwaitingCheck;

        var response = await client.PostAsync($"/api/games/challenges/{seeded.ChallengeId}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.SocialChallengeRuns.Single(run => run.Id == seeded.Id);
        stored.Status.Should().Be(SocialChallengeRunStatus.Active);
        stored.SolvedAt.Should().BeNull();
        stored.Participants.Select(participant => participant.PlayerId).Should().BeEquivalentTo(seeded.Participants.Select(participant => participant.PlayerId));
    }

    [Fact]
    public async Task Check_of_a_challenge_without_a_run_is_rejected_and_no_run_is_created()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var challenge = SocialChallengeSeed.PublishedSquareGatheringOpenNow;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var runCountBefore = arrangeContext.SocialChallengeRuns.Count();

        var response = await client.PostAsync($"/api/games/challenges/{challenge.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallengeRuns.Count().Should().Be(runCountBefore);
        assertContext.SocialChallengeRuns.Should().NotContain(run => run.ChallengeId == challenge.Id);
    }

    [Fact]
    public async Task Anonymous_user_cannot_check_a_social_challenge_run()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/challenges/{SocialChallengeSeed.PublishedPromenadeWalkOpenNow.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_a_social_challenge_run()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/challenges/{SocialChallengeSeed.PublishedPromenadeWalkOpenNow.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
