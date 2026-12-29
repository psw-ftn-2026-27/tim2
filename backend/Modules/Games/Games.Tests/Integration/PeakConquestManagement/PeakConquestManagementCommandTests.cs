using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PeakChallengeManagement;
using Games.Application.PeakConquestManagement;
using Games.Domain.Locations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PeakConquestManagement;

public class PeakConquestManagementCommandTests : BaseIntegrationTest
{
    private static readonly PeakConquest Seeded = PeakConquestSeed.DraftReorderedWithOneMissingLocation;

    public PeakConquestManagementCommandTests(GamesApiFactory factory) : base(factory) { }

    private static CreatePeakConquestDto CreateRequest() => new("Vrhovi Tare", "Uspon za iskusne klubove.", PeakConquestDifficulty.Hard);

    private static UpdatePeakConquestDto UpdateRequest() => new("Lagani vrhovi", "Uspon za nove klubove.", PeakConquestDifficulty.Easy);

    [Fact]
    public async Task Administrator_creates_a_draft_conquest_without_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = CreateRequest();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquests.Count();

        var response = await client.PostAsJsonAsync("/api/games/peak-conquests", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquests.Count().Should().Be(countBefore + 1);
        var stored = assertContext.PeakConquests.Single(conquest => conquest.Id == createdId);
        stored.Name.Should().Be(request.Name);
        stored.Description.Should().Be(request.Description);
        stored.Difficulty.Should().Be(request.Difficulty);
        stored.Status.Should().Be(PeakConquestStatus.Draft);
        stored.Challenges.Should().BeEmpty();
    }

    [Fact]
    public async Task Conquest_with_invalid_data_is_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquests.Count();

        var response = await client.PostAsJsonAsync("/api/games/peak-conquests", CreateRequest() with { Name = "ab" }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquests.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_a_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/games/peak-conquests", CreateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_create_a_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync("/api/games/peak-conquests", CreateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_changes_the_data_of_a_draft_conquest_and_its_challenges_stay()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = UpdateRequest();

        var response = await client.PutAsJsonAsync($"/api/games/peak-conquests/{Seeded.Id}", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PeakConquests.Single(conquest => conquest.Id == Seeded.Id);
        stored.Name.Should().Be(request.Name);
        stored.Description.Should().Be(request.Description);
        stored.Difficulty.Should().Be(request.Difficulty);
        stored.Challenges.Should().Equal(Seeded.Challenges);
    }

    [Fact]
    public async Task Changing_a_conquest_with_invalid_data_leaves_the_stored_conquest_unchanged()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync($"/api/games/peak-conquests/{Seeded.Id}", UpdateRequest() with { Description = " " }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PeakConquests.Single(conquest => conquest.Id == Seeded.Id);
        stored.Name.Should().Be(Seeded.Name);
        stored.Description.Should().Be(Seeded.Description);
        stored.Difficulty.Should().Be(Seeded.Difficulty);
        stored.LastChangedAt.Should().Be(Seeded.LastChangedAt);
    }

    [Fact]
    public async Task Changing_an_unknown_conquest_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquests.Count();

        var response = await client.PutAsJsonAsync($"/api/games/peak-conquests/{unknownId}", UpdateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquests.Count().Should().Be(countBefore);
        assertContext.PeakConquests.Should().NotContain(conquest => conquest.Id == unknownId);
    }

    // The administrator loaded the conquest before another request added a challenge to it, and saves after it.
    // Without the concurrency token both challenges would be stored with the same number.
    [Fact]
    public async Task Change_of_a_conquest_that_got_a_challenge_in_the_meantime_is_turned_away()
    {
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var conquest = lateContext.PeakConquests.Single(conquest => conquest.Id == Seeded.Id);
        await AddChallengeAsync("Stigao prvi");
        conquest.AddChallenge(
            new SocialChallengeContent("Stigao drugi", new TimeOnly(12, 0), TimeSpan.FromHours(1), 4, 100, 20, "Bravo!", new Location(45.1520, 19.7120)),
            DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PeakConquests.Single(conquest => conquest.Id == Seeded.Id);
        stored.Challenges.Select(challenge => challenge.Content.Name)
            .Should().Equal([.. Seeded.Challenges.Select(challenge => challenge.Content.Name), "Stigao prvi"]);
        stored.Challenges.Select(challenge => challenge.Number).Should().Equal(Enumerable.Range(1, Seeded.Challenges.Count + 1));
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/games/peak-conquests/{Seeded.Id}", UpdateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_change_a_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync($"/api/games/peak-conquests/{Seeded.Id}", UpdateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_deletes_a_draft_conquest_and_it_is_gone_with_its_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var challengeIds = Seeded.Challenges.Select(challenge => challenge.Id).ToList();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquests.Count();

        var response = await client.DeleteAsync($"/api/games/peak-conquests/{Seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquests.Count().Should().Be(countBefore - 1);
        assertContext.PeakConquests.Should().NotContain(conquest => conquest.Id == Seeded.Id);
        assertContext.Set<PeakChallenge>().Should().NotContain(challenge => challengeIds.Contains(challenge.Id));
    }

    [Fact]
    public async Task Deleting_an_archived_conquest_a_club_registered_for_is_rejected_and_it_stays_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var archived = PeakConquestSeed.ArchivedWithRegisteredPhotographers;

        var response = await client.DeleteAsync($"/api/games/peak-conquests/{archived.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PeakConquests.Single(conquest => conquest.Id == archived.Id);
        stored.Status.Should().Be(PeakConquestStatus.Archived);
        stored.Challenges.Should().Equal(archived.Challenges);
    }

    [Fact]
    public async Task Deleting_an_unknown_conquest_is_rejected_and_nothing_is_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquests.Count();

        var response = await client.DeleteAsync($"/api/games/peak-conquests/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquests.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/games/peak-conquests/{Seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_delete_a_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/games/peak-conquests/{Seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task AddChallengeAsync(string name)
    {
        using var scope = Factory.Services.CreateScope();
        var content = new PeakChallengeContentDto(name, new TimeOnly(12, 0), TimeSpan.FromHours(1), 4, 100, 20, "Bravo!", null);
        await scope.ServiceProvider.GetRequiredService<PeakChallengeManagementService>().AddAsync(Seeded.Id, content);
    }
}
