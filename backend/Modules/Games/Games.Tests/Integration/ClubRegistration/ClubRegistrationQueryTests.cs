using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ClubRegistration;
using Games.Application.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Games.Tests.Integration.ClubRegistration;

public class ClubRegistrationQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/peak-conquest-registrations";

    public ClubRegistrationQueryTests(GamesApiFactory factory) : base(factory) { }

    private static string ClubUrl(PeakConquest conquest) => $"{Url}/clubs/{SocialReseed.PhotographersClubId}?conquestId={conquest.Id}";

    // SecondExplorer is also a member of the sailors' club, which is not here. The names are the ones of the seeds of
    // module Social.
    [Fact]
    public async Task Owner_sees_their_own_clubs_by_name_without_the_ones_they_have_only_joined()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var clubs = await client.GetFromJsonAsync<List<OwnedClubDto>>($"{Url}/clubs", JsonOptions);

        clubs!.Select(club => club.Name).Should().Equal("Biciklisti uz Dunav", "Fotografi Novog Sada");
        clubs.Should().Contain(club => club.Id == SocialReseed.PhotographersClubId);
    }

    [Fact]
    public async Task Anonymous_user_does_not_get_owned_clubs()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"{Url}/clubs");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_does_not_get_owned_clubs()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"{Url}/clubs");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // The emails are the ones IdentityReseed puts into the identity schema.
    [Fact]
    public async Task Owner_sees_all_members_of_the_club_with_themselves_and_its_active_registration()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var registration = PeakConquestRegistrationSeed.PhotographersForPublished;

        var club = await client.GetFromJsonAsync<ClubForRegistrationDto>(ClubUrl(PeakConquestSeed.PublishedWithRegisteredPhotographers), JsonOptions);

        club!.Members.Should().BeEquivalentTo(
        [
            new ClubMemberDto(WellKnownUsers.SecondExplorer, "second-explorer@test.com"),
            new ClubMemberDto(WellKnownUsers.Explorer, "explorer@test.com"),
            new ClubMemberDto(WellKnownUsers.ThirdExplorer, "third-explorer@test.com")
        ]);
        club.ActiveRegistrationId.Should().Be(registration.Id);
        club.MissingBadges.Should().BeNull();
    }

    // The photographers completed one easy conquest. Their withdrawn, active and archived registrations bring no badge, and
    // neither do the three easy conquests the sailors completed.
    [Fact]
    public async Task Owner_sees_which_badges_the_club_still_needs_for_a_medium_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var club = await client.GetFromJsonAsync<ClubForRegistrationDto>(ClubUrl(PeakConquestSeed.PublishedMedium), JsonOptions);

        club!.MissingBadges.Should().Be(new MissingBadgesDto(2, PeakConquestDifficulty.Easy));
    }

    [Fact]
    public async Task Owner_sees_that_the_club_has_already_completed_the_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var conquest = PeakConquestSeed.PublishedCompletedBySailors;

        var club = await client.GetFromJsonAsync<ClubForRegistrationDto>(
            $"{Url}/clubs/{SocialReseed.SailorsClubId}?conquestId={conquest.Id}", JsonOptions);

        club!.HasCompletedConquest.Should().BeTrue();
        club.ActiveRegistrationId.Should().BeNull();
    }

    [Fact]
    public async Task Member_who_does_not_own_the_club_does_not_get_its_members()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(ClubUrl(PeakConquestSeed.PublishedWithRegisteredPhotographers));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
