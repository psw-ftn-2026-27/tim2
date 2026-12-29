using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PeakChallengeManagement;
using Games.Application.PeakConquestLifecycle;
using Games.Domain.PeakConquests;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PeakConquestLifecycle;

public class PeakConquestLifecycleCommandTests : BaseIntegrationTest
{
    // The parts of the rejection the administrator reads when a draft is not complete.
    private const string TooFewChallenges = "at least 3 challenges";
    private const string ChallengesWithoutLocation = "without a location: 1, 2";

    public PeakConquestLifecycleCommandTests(GamesApiFactory factory) : base(factory) { }

    private static string UrlOf(PeakConquest conquest, string action) => $"/api/games/peak-conquests/{conquest.Id}/{action}";

    private static PublishPeakConquestDto PublishRequest(PeakConquest conquest) => new(conquest.LastChangedAt);

    private PeakConquest LoadStored(PeakConquest seeded)
    {
        using var context = Factory.CreateContext<GamesDbContext>();
        return context.PeakConquests.Single(conquest => conquest.Id == seeded.Id);
    }

    [Fact]
    public async Task Administrator_publishes_a_complete_draft_and_it_is_stored_as_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var draft = PeakConquestSeed.CompleteDraft;

        var response = await client.PostAsJsonAsync(UrlOf(draft, "publish"), PublishRequest(draft));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        LoadStored(draft).Status.Should().Be(PeakConquestStatus.Published);
    }

    [Fact]
    public async Task Publishing_an_incomplete_draft_is_rejected_with_everything_it_lacks_and_it_stays_a_draft()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var draft = PeakConquestSeed.DraftWithTwoChallengesWithoutLocation;

        var response = await client.PostAsJsonAsync(UrlOf(draft, "publish"), PublishRequest(draft));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain(TooFewChallenges).And.Contain(ChallengesWithoutLocation);
        LoadStored(draft).Status.Should().Be(PeakConquestStatus.Draft);
    }

    // What the draft lacks is of no use to an administrator who has not seen its new data yet.
    [Fact]
    public async Task Publishing_an_incomplete_draft_changed_since_it_was_loaded_is_rejected_without_saying_what_it_lacks()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var draft = PeakConquestSeed.DraftWithTwoChallengesWithoutLocation;
        var request = new PublishPeakConquestDto(draft.LastChangedAt.AddMinutes(-1));

        var response = await client.PostAsJsonAsync(UrlOf(draft, "publish"), request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain(TooFewChallenges).And.NotContain(ChallengesWithoutLocation);
        LoadStored(draft).Status.Should().Be(PeakConquestStatus.Draft);
    }

    // The administrator's request loaded the conquest before another request added a challenge to it, and saves after it.
    // Without the concurrency token the conquest would be published with a challenge the administrator has not seen.
    [Fact]
    public async Task Publishing_a_conquest_that_got_a_challenge_in_the_meantime_is_turned_away()
    {
        var draft = PeakConquestSeed.CompleteDraft;
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var conquest = lateContext.PeakConquests.Single(conquest => conquest.Id == draft.Id);
        await AddChallengeAsync(draft, "Stigao prvi");
        conquest.Publish(draft.LastChangedAt);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        var stored = LoadStored(draft);
        stored.Status.Should().Be(PeakConquestStatus.Draft);
        stored.Challenges.Select(challenge => challenge.Content.Name)
            .Should().Equal([.. draft.Challenges.Select(challenge => challenge.Content.Name), "Stigao prvi"]);
    }

    [Fact]
    public async Task Publishing_an_unknown_conquest_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquests.Count();

        var response = await client.PostAsJsonAsync($"/api/games/peak-conquests/{unknownId}/publish", PublishRequest(PeakConquestSeed.CompleteDraft));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquests.Count().Should().Be(countBefore);
        assertContext.PeakConquests.Should().NotContain(conquest => conquest.Id == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_publish_a_conquest()
    {
        var client = Factory.CreateClient();
        var draft = PeakConquestSeed.CompleteDraft;

        var response = await client.PostAsJsonAsync(UrlOf(draft, "publish"), PublishRequest(draft));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_publish_a_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var draft = PeakConquestSeed.CompleteDraft;

        var response = await client.PostAsJsonAsync(UrlOf(draft, "publish"), PublishRequest(draft));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_retires_a_published_conquest_and_it_is_stored_as_retired()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var published = PeakConquestSeed.Published;

        var response = await client.PostAsync(UrlOf(published, "retire"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        LoadStored(published).Status.Should().Be(PeakConquestStatus.Retired);
    }

    [Fact]
    public async Task Retiring_a_draft_conquest_is_rejected_and_its_stored_state_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var draft = PeakConquestSeed.CompleteDraft;

        var response = await client.PostAsync(UrlOf(draft, "retire"), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        LoadStored(draft).Status.Should().Be(PeakConquestStatus.Draft);
    }

    [Fact]
    public async Task Retiring_an_unknown_conquest_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquests.Count();

        var response = await client.PostAsync($"/api/games/peak-conquests/{unknownId}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquests.Count().Should().Be(countBefore);
        assertContext.PeakConquests.Should().NotContain(conquest => conquest.Id == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_retire_a_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(UrlOf(PeakConquestSeed.Published, "retire"), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_retire_a_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync(UrlOf(PeakConquestSeed.Published, "retire"), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_archives_a_retired_conquest_and_it_is_stored_as_archived()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var retired = PeakConquestSeed.Retired;

        var response = await client.PostAsync(UrlOf(retired, "archive"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        LoadStored(retired).Status.Should().Be(PeakConquestStatus.Archived);
    }

    [Fact]
    public async Task Archiving_a_published_conquest_is_rejected_and_its_stored_state_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var published = PeakConquestSeed.Published;

        var response = await client.PostAsync(UrlOf(published, "archive"), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        LoadStored(published).Status.Should().Be(PeakConquestStatus.Published);
    }

    [Fact]
    public async Task Archiving_an_unknown_conquest_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquests.Count();

        var response = await client.PostAsync($"/api/games/peak-conquests/{unknownId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquests.Count().Should().Be(countBefore);
        assertContext.PeakConquests.Should().NotContain(conquest => conquest.Id == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_archive_a_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(UrlOf(PeakConquestSeed.Retired, "archive"), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_archive_a_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync(UrlOf(PeakConquestSeed.Retired, "archive"), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task AddChallengeAsync(PeakConquest conquest, string name)
    {
        using var scope = Factory.Services.CreateScope();
        var content = new PeakChallengeContentDto(name, new TimeOnly(12, 0), TimeSpan.FromHours(1), 4, 100, 20, "Bravo!", null);
        await scope.ServiceProvider.GetRequiredService<PeakChallengeManagementService>().AddAsync(conquest.Id, content);
    }
}
