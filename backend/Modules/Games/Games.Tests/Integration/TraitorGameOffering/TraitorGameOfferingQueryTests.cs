using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TraitorGameOffering;
using Games.Domain.TraitorGames;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorGameOffering;

public class TraitorGameOfferingQueryTests : BaseIntegrationTest
{
    public TraitorGameOfferingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Failed_offer_is_shown_with_the_reason_to_a_player_who_accepted_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = TraitorGameSeed.LibraryGatheringOfferFailedForLackOfPlayers;

        var offer = await client.GetFromJsonAsync<TraitorOfferDto>($"/api/games/traitor-games/offer?challengeId={seeded.ChallengeId}", JsonOptions);

        offer!.GameId.Should().Be(seeded.Id);
        offer.Status.Should().Be(TraitorGameStatus.Failed);
        offer.FailureReason.Should().Be(TraitorGameFailureReason.NotEnoughPlayers);
        offer.Response.Should().Be(TraitorGameResponse.Accepted);
    }

    [Fact]
    public async Task Player_who_declined_the_offer_is_shown_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = TraitorGameSeed.LibraryGatheringOfferFailedForLackOfPlayers;

        var response = await client.GetAsync($"/api/games/traitor-games/offer?challengeId={seeded.ChallengeId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
