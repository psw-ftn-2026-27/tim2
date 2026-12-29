using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Locations;
using Games.Application.PeakChallengeManagement;
using Games.Domain.Locations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PeakChallengeManagement;

public class PeakChallengeManagementCommandTests : BaseIntegrationTest
{
    private static readonly PeakConquest Seeded = PeakConquestSeed.DraftReorderedWithOneMissingLocation;
    private static readonly string ChallengesUrl = $"/api/games/peak-conquests/{Seeded.Id}/challenges";

    public PeakChallengeManagementCommandTests(GamesApiFactory factory) : base(factory) { }

    private static PeakChallengeContentDto ContentRequest() =>
        new("Noćni uspon", new TimeOnly(21, 0), TimeSpan.FromMinutes(150), 6, 250, 90, "Popeli ste se po mraku.", new LocationDto(45.1600, 19.7200));

    private static SocialChallengeContent RequestedContent() =>
        new("Noćni uspon", new TimeOnly(21, 0), TimeSpan.FromMinutes(150), 6, 250, 90, "Popeli ste se po mraku.", new Location(45.1600, 19.7200));

    private static string UnknownConquestUrl(PeakChallenge challenge) =>
        $"/api/games/peak-conquests/{Guid.NewGuid()}/challenges/{challenge.Id}";

    private PeakConquest LoadStored()
    {
        using var context = Factory.CreateContext<GamesDbContext>();
        return context.PeakConquests.Single(conquest => conquest.Id == Seeded.Id);
    }

    private static void ShouldHoldInOrder(PeakConquest stored, params PeakChallenge[] expected)
    {
        stored.Challenges.Should().Equal(expected);
        stored.Challenges.Select(challenge => challenge.Number).Should().Equal(Enumerable.Range(1, expected.Length));
    }

    private void StoredChallengesShouldBeUnchanged()
    {
        var stored = LoadStored();
        ShouldHoldInOrder(stored, [.. Seeded.Challenges]);
        stored.Challenges.Select(challenge => challenge.Content).Should().Equal(Seeded.Challenges.Select(challenge => challenge.Content));
        stored.LastChangedAt.Should().Be(Seeded.LastChangedAt);
    }

    [Fact]
    public async Task Administrator_adds_a_challenge_and_it_is_stored_at_the_end()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(ChallengesUrl, ContentRequest());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var stored = LoadStored();
        stored.Challenges.Should().HaveCount(Seeded.Challenges.Count + 1);
        stored.Challenges[^1].Number.Should().Be(Seeded.Challenges.Count + 1);
        stored.Challenges[^1].Content.Should().Be(RequestedContent());
    }

    [Fact]
    public async Task Challenge_with_invalid_data_is_not_added()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(ChallengesUrl, ContentRequest() with { Xp = 0 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Adding_a_challenge_to_an_unknown_conquest_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.Set<PeakChallenge>().Count();

        var response = await client.PostAsJsonAsync($"/api/games/peak-conquests/{Guid.NewGuid()}/challenges", ContentRequest());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Set<PeakChallenge>().Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_add_a_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(ChallengesUrl, ContentRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_add_a_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(ChallengesUrl, ContentRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // The seeded challenge at index 2 has no location, so the change also stores one for the first time.
    [Fact]
    public async Task Administrator_changes_a_challenge_and_only_its_content_is_stored_anew()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var challenge = Seeded.Challenges[2];

        var response = await client.PutAsJsonAsync($"{ChallengesUrl}/{challenge.Id}", ContentRequest());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var stored = LoadStored();
        ShouldHoldInOrder(stored, [.. Seeded.Challenges]);
        stored.Challenges.Select(storedChallenge => storedChallenge.Content).Should().Equal(
            Seeded.Challenges[0].Content, Seeded.Challenges[1].Content, RequestedContent(), Seeded.Challenges[3].Content);
    }

    [Fact]
    public async Task Changing_a_challenge_with_invalid_data_leaves_the_stored_challenge_unchanged()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync($"{ChallengesUrl}/{Seeded.Challenges[1].Id}", ContentRequest() with { RequiredParticipants = 1 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Changing_a_challenge_of_an_unknown_conquest_is_rejected_and_the_challenge_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(UnknownConquestUrl(Seeded.Challenges[1]), ContentRequest());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_challenge_of_a_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync($"{ChallengesUrl}/{Seeded.Challenges[1].Id}", ContentRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_change_a_challenge_of_a_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync($"{ChallengesUrl}/{Seeded.Challenges[1].Id}", ContentRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Challenge_moved_up_is_stored_in_front_of_the_previous_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var before = Seeded.Challenges;

        var response = await client.PostAsync($"{ChallengesUrl}/{before[2].Id}/move-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        ShouldHoldInOrder(LoadStored(), before[0], before[2], before[1], before[3]);
    }

    [Fact]
    public async Task Moving_the_first_challenge_up_is_rejected_and_the_stored_order_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"{ChallengesUrl}/{Seeded.Challenges[0].Id}/move-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Moving_a_challenge_of_an_unknown_conquest_up_is_rejected_and_the_stored_order_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"{UnknownConquestUrl(Seeded.Challenges[2])}/move-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Anonymous_user_cannot_move_a_challenge_up()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{ChallengesUrl}/{Seeded.Challenges[2].Id}/move-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_move_a_challenge_up()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{ChallengesUrl}/{Seeded.Challenges[2].Id}/move-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Challenge_moved_down_is_stored_behind_the_next_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var before = Seeded.Challenges;

        var response = await client.PostAsync($"{ChallengesUrl}/{before[0].Id}/move-down", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        ShouldHoldInOrder(LoadStored(), before[1], before[0], before[2], before[3]);
    }

    [Fact]
    public async Task Moving_the_last_challenge_down_is_rejected_and_the_stored_order_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"{ChallengesUrl}/{Seeded.Challenges[^1].Id}/move-down", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Moving_a_challenge_of_an_unknown_conquest_down_is_rejected_and_the_stored_order_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"{UnknownConquestUrl(Seeded.Challenges[0])}/move-down", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Anonymous_user_cannot_move_a_challenge_down()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{ChallengesUrl}/{Seeded.Challenges[0].Id}/move-down", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_move_a_challenge_down()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{ChallengesUrl}/{Seeded.Challenges[0].Id}/move-down", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Challenge_removed_from_the_middle_leaves_no_gap_in_the_stored_numbers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var before = Seeded.Challenges;

        var response = await client.DeleteAsync($"{ChallengesUrl}/{before[1].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        ShouldHoldInOrder(LoadStored(), before[0], before[2], before[3]);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Set<PeakChallenge>().Should().NotContain(challenge => challenge.Id == before[1].Id);
    }

    [Fact]
    public async Task Removing_a_challenge_that_is_not_in_the_conquest_is_rejected_and_the_stored_challenges_stay_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"{ChallengesUrl}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Removing_a_challenge_of_an_unknown_conquest_is_rejected_and_the_stored_challenges_stay_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync(UnknownConquestUrl(Seeded.Challenges[1]));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredChallengesShouldBeUnchanged();
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"{ChallengesUrl}/{Seeded.Challenges[1].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_remove_a_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"{ChallengesUrl}/{Seeded.Challenges[1].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
