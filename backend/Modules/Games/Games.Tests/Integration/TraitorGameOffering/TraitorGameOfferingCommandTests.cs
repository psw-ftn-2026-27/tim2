using System.Net;
using FluentAssertions;
using Games.Domain.TraitorGames;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorGameOffering;

public class TraitorGameOfferingCommandTests : BaseIntegrationTest
{
    public TraitorGameOfferingCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Fourth_confirmation_when_everyone_answered_writes_a_game_in_progress_with_a_traitor_among_the_players_and_their_tasks()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningOfferAwaitingOnlyThirdExplorer;

        var response = await client.PostAsync($"/api/games/traitor-games/{seeded.Id}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == seeded.Id);
        stored.Status.Should().Be(TraitorGameStatus.InProgress);
        stored.StartedAt.Should().NotBeNull();
        stored.Players.Select(player => player.PlayerId).Should().Contain(stored.TraitorId!.Value);
        stored.Players.Should().OnlyContain(player => player.Response == TraitorGameResponse.Accepted && player.Tasks.Count == 2);
    }

    [Fact]
    public async Task Accepting_from_outside_the_challenge_range_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningOfferAwaitingExplorerAndThirdExplorer;

        var response = await client.PostAsync($"/api/games/traitor-games/{seeded.Id}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == seeded.Id);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.Explorer).Response.Should().Be(TraitorGameResponse.Pending);
        stored.Status.Should().Be(TraitorGameStatus.Offered);
    }

    [Fact]
    public async Task Accepting_without_a_saved_position_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningOfferAwaitingOnlyThirdExplorer;

        var response = await client.PostAsync($"/api/games/traitor-games/{seeded.Id}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == seeded.Id);
        stored.Status.Should().Be(TraitorGameStatus.Offered);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.ThirdExplorer).Response.Should().Be(TraitorGameResponse.Pending);
    }

    [Fact]
    public async Task Anonymous_user_cannot_accept_a_traitor_game_offer()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningOfferAwaitingOnlyThirdExplorer.Id}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_accept_a_traitor_game_offer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningOfferAwaitingOnlyThirdExplorer.Id}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Declining_an_offer_writes_the_players_answer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningOfferAwaitingExplorerAndThirdExplorer;

        var response = await client.PostAsync($"/api/games/traitor-games/{seeded.Id}/decline", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == seeded.Id);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.Explorer).Response.Should().Be(TraitorGameResponse.Declined);
        stored.Status.Should().Be(TraitorGameStatus.Offered);
    }

    [Fact]
    public async Task Declining_after_accepting_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningOfferAwaitingExplorerAndThirdExplorer;

        var response = await client.PostAsync($"/api/games/traitor-games/{seeded.Id}/decline", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == seeded.Id);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.SixthExplorer).Response.Should().Be(TraitorGameResponse.Accepted);
    }

    [Fact]
    public async Task Declining_an_offer_that_does_not_exist_is_rejected_and_no_answer_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var declinedCountBefore = arrangeContext.TraitorGames.SelectMany(game => game.Players).Count(player => player.Response == TraitorGameResponse.Declined);

        var response = await client.PostAsync($"/api/games/traitor-games/{Guid.NewGuid()}/decline", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.SelectMany(game => game.Players).Count(player => player.Response == TraitorGameResponse.Declined).Should().Be(declinedCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_decline_a_traitor_game_offer()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningOfferAwaitingExplorerAndThirdExplorer.Id}/decline", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_decline_a_traitor_game_offer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningOfferAwaitingExplorerAndThirdExplorer.Id}/decline", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Check_of_an_offer_that_ended_without_four_confirmations_writes_the_failed_offer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = TraitorGameSeed.LibraryGatheringOfferEndedYesterdayWithTwoConfirmations;

        var response = await client.PostAsync($"/api/games/traitor-games/{seeded.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == seeded.Id);
        stored.Status.Should().Be(TraitorGameStatus.Failed);
        stored.FailureReason.Should().Be(TraitorGameFailureReason.NotEnoughPlayers);
    }

    [Fact]
    public async Task Check_by_a_player_who_is_not_in_the_offer_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");
        var seeded = TraitorGameSeed.LibraryGatheringOfferEndedYesterdayWithTwoConfirmations;

        var response = await client.PostAsync($"/api/games/traitor-games/{seeded.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Single(game => game.Id == seeded.Id).Status.Should().Be(TraitorGameStatus.Offered);
    }

    [Fact]
    public async Task Check_of_an_offer_that_does_not_exist_is_rejected_and_no_offer_is_closed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var failedCountBefore = arrangeContext.TraitorGames.Count(game => game.Status == TraitorGameStatus.Failed);

        var response = await client.PostAsync($"/api/games/traitor-games/{Guid.NewGuid()}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Count(game => game.Status == TraitorGameStatus.Failed).Should().Be(failedCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_check_a_traitor_game_offer()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/traitor-games/{TraitorGameSeed.LibraryGatheringOfferEndedYesterdayWithTwoConfirmations.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_a_traitor_game_offer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/traitor-games/{TraitorGameSeed.LibraryGatheringOfferEndedYesterdayWithTwoConfirmations.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
