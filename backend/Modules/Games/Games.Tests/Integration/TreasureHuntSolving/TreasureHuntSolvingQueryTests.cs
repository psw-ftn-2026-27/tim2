using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TreasureHuntSolving;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntSolving;

public class TreasureHuntSolvingQueryTests : BaseIntegrationTest
{
    public TreasureHuntSolvingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Progress_does_not_return_the_photos_of_locked_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var treasureHunt = TreasureHuntSeed.PublishedKalemegdanTrail;

        var progress = await client.GetFromJsonAsync<TreasureHuntProgressDto>($"/api/games/treasure-hunts/{treasureHunt.Id}/progress", JsonOptions);

        progress!.Phase.Should().Be(TreasureHuntProgressPhase.InProgress);
        var active = progress.Steps.Single(step => step.Index == 1);
        active.State.Should().Be(TreasureHuntStepState.Active);
        active.ImageUrls.Should().Equal(treasureHunt.LocationChallenges[0].Layout.HiddenPoints.Select(point => point.ImageUrl));
        var locked = progress.Steps.Single(step => step.Index == 2);
        locked.State.Should().Be(TreasureHuntStepState.Locked);
        locked.ImageUrls.Should().BeNull();
    }
}
