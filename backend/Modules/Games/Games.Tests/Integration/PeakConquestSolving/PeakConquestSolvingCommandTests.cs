using System.Net;
using FluentAssertions;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Games.Tests.Integration.PeakConquestSolving;

// ThirdExplorer and FourthExplorer stand where the challenges are, Explorer and SecondExplorer do not.
public class PeakConquestSolvingCommandTests : BaseIntegrationTest
{
    private static readonly PeakConquestRegistration OnSecondChallenge = PeakConquestRegistrationSeed.PhotographersOnSecondChallenge;
    private static readonly PeakChallenge SecondChallenge = PeakConquestSeed.PublishedOpenNow.Challenges[1];
    private static readonly PeakConquestRegistration AwaitingCheck = PeakConquestRegistrationSeed.PhotographersAwaitingCheck;
    private static readonly PeakChallenge AwaitedChallenge = PeakConquestSeed.PublishedOpenNowForTwoClubs.Challenges[0];

    public PeakConquestSolvingCommandTests(GamesApiFactory factory) : base(factory) { }

    private static string UrlOf(PeakConquestRegistration registration, PeakChallenge challenge, string action) =>
        $"/api/games/peak-conquest-registrations/{registration.Id}/challenges/{challenge.Id}/{action}";

    private PeakConquestRegistration LoadStored(PeakConquestRegistration seeded)
    {
        using var context = Factory.CreateContext<GamesDbContext>();
        return context.PeakConquestRegistrations.Single(registration => registration.Id == seeded.Id);
    }

    private static List<Guid> PlayersAt(PeakConquestRegistration registration, PeakChallenge challenge) =>
        registration.Attempts.Single(attempt => attempt.ChallengeId == challenge.Id).Participants
            .Select(participant => participant.PlayerId)
            .ToList();

    [Fact]
    public async Task Participant_in_range_joins_the_current_challenge_and_is_written_into_the_attempt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync(UrlOf(OnSecondChallenge, SecondChallenge, "join"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        PlayersAt(LoadStored(OnSecondChallenge), SecondChallenge)
            .Should().BeEquivalentTo([WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer]);
    }

    [Fact]
    public async Task Joining_from_outside_the_range_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync(UrlOf(OnSecondChallenge, SecondChallenge, "join"), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        PlayersAt(LoadStored(OnSecondChallenge), SecondChallenge).Should().Equal(WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Joining_by_someone_outside_the_team_is_rejected_as_if_the_registration_did_not_exist_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.PostAsync(UrlOf(OnSecondChallenge, SecondChallenge, "join"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        PlayersAt(LoadStored(OnSecondChallenge), SecondChallenge).Should().Equal(WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Anonymous_user_cannot_join_a_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(UrlOf(OnSecondChallenge, SecondChallenge, "join"), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_join_a_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(UrlOf(OnSecondChallenge, SecondChallenge, "join"), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Check_that_solves_the_challenge_writes_the_solution_and_the_xp_and_leaves_each_participant_one_notification()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var explorerBefore = await NotificationsOfAsync(WellKnownUsers.Explorer);
        var thirdExplorerBefore = await NotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsync(UrlOf(AwaitingCheck, AwaitedChallenge, "checks"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var solved = LoadStored(AwaitingCheck).SolvedAttempt(AwaitedChallenge.Id);
        solved.Should().NotBeNull();
        solved!.Participants.Select(participant => (participant.PlayerId, participant.EarnedXp)).Should().BeEquivalentTo(new (Guid, int?)[]
        {
            (WellKnownUsers.Explorer, AwaitedChallenge.Content.Xp),
            (WellKnownUsers.ThirdExplorer, AwaitedChallenge.Content.Xp)
        });
        var receivedByExplorer = (await NotificationsOfAsync(WellKnownUsers.Explorer))
            .Where(notification => explorerBefore.All(old => old.Id != notification.Id));
        var receivedByThirdExplorer = (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer))
            .Where(notification => thirdExplorerBefore.All(old => old.Id != notification.Id));
        foreach (var notification in new[] { receivedByExplorer.Should().ContainSingle().Subject, receivedByThirdExplorer.Should().ContainSingle().Subject })
        {
            notification.Type.Should().Be("Challenge");
            notification.Link.Should().Be($"/games/play/peak-conquest-registrations/{AwaitingCheck.Id}");
            notification.Text.Should().Contain(AwaitedChallenge.Content.Name).And.Contain($"{AwaitedChallenge.Content.Xp} XP");
        }
    }

    // The same check would solve the awaited challenge, but this one belongs to another conquest.
    [Fact]
    public async Task Check_for_a_challenge_of_another_conquest_solves_nothing_and_leaves_no_notification()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var explorerBefore = await NotificationsOfAsync(WellKnownUsers.Explorer);
        var secondExplorerBefore = await NotificationsOfAsync(WellKnownUsers.SecondExplorer);
        var thirdExplorerBefore = await NotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsync(UrlOf(AwaitingCheck, SecondChallenge, "checks"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var stored = LoadStored(AwaitingCheck);
        stored.SolvedChallengeCount().Should().Be(0);
        PlayersAt(stored, AwaitedChallenge).Should().BeEquivalentTo([WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer]);
        (await NotificationsOfAsync(WellKnownUsers.Explorer)).Should().BeEquivalentTo(explorerBefore);
        (await NotificationsOfAsync(WellKnownUsers.SecondExplorer)).Should().BeEquivalentTo(secondExplorerBefore);
        (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer)).Should().BeEquivalentTo(thirdExplorerBefore);
    }

    [Fact]
    public async Task Check_by_someone_outside_the_team_is_rejected_as_if_the_registration_did_not_exist_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.PostAsync(UrlOf(AwaitingCheck, AwaitedChallenge, "checks"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var stored = LoadStored(AwaitingCheck);
        stored.SolvedChallengeCount().Should().Be(0);
        PlayersAt(stored, AwaitedChallenge).Should().BeEquivalentTo([WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer]);
    }

    // Both checks loaded the registration before either of them saved. Without LastChangedAt the late one would only
    // delete the row of its player, together with the XP that player has just earned.
    [Fact]
    public async Task Check_that_removes_a_player_while_another_one_solves_the_challenge_is_turned_away_and_the_xp_stays()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var registration = lateContext.PeakConquestRegistrations.Single(registration => registration.Id == AwaitingCheck.Id);
        var conquest = lateContext.PeakConquests.Single(conquest => conquest.Id == AwaitingCheck.ConquestId);
        var roster = new ClubRoster(
            SocialReseed.PhotographersClubId,
            WellKnownUsers.SecondExplorer,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer]);
        await client.PostAsync(UrlOf(AwaitingCheck, AwaitedChallenge, "checks"), null);
        new PeakChallengeSolver().Check(
            conquest, registration, AwaitedChallenge.Id, roster, [], WellKnownUsers.Explorer, null, DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        LoadStored(AwaitingCheck).SolvedAttempt(AwaitedChallenge.Id)!.Participants
            .Single(participant => participant.PlayerId == WellKnownUsers.Explorer)
            .EarnedXp.Should().Be(AwaitedChallenge.Content.Xp);
    }

    // ThirdExplorer is in the attempts of both clubs. The late check of the other club read the awarded players before
    // the photographers' solution was saved, so only the conquest's row, changed by LastSolvedAt, can turn it away.
    [Fact]
    public async Task Second_of_two_clubs_that_solve_the_same_challenge_at_once_is_turned_away_and_their_common_player_has_the_xp_once()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var otherClub = PeakConquestRegistrationSeed.OtherClubAwaitingCheck;
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var registration = lateContext.PeakConquestRegistrations.Single(registration => registration.Id == otherClub.Id);
        var conquest = lateContext.PeakConquests.Single(conquest => conquest.Id == otherClub.ConquestId);
        var roster = new ClubRoster(
            otherClub.ClubId, WellKnownUsers.FourthExplorer, [WellKnownUsers.FourthExplorer, WellKnownUsers.ThirdExplorer]);
        await client.PostAsync(UrlOf(AwaitingCheck, AwaitedChallenge, "checks"), null);
        new PeakChallengeSolver().Check(
            conquest, registration, AwaitedChallenge.Id, roster, [], WellKnownUsers.ThirdExplorer, AwaitedChallenge.Content.Location, DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        LoadStored(otherClub).SolvedChallengeCount().Should().Be(0);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquestRegistrations
            .SelectMany(stored => stored.Attempts)
            .Where(attempt => attempt.ChallengeId == AwaitedChallenge.Id)
            .SelectMany(attempt => attempt.Participants)
            .Count(participant => participant.PlayerId == WellKnownUsers.ThirdExplorer && participant.EarnedXp != null)
            .Should().Be(1);
    }

    [Fact]
    public async Task Anonymous_user_cannot_check_a_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(UrlOf(AwaitingCheck, AwaitedChallenge, "checks"), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_a_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(UrlOf(AwaitingCheck, AwaitedChallenge, "checks"), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
