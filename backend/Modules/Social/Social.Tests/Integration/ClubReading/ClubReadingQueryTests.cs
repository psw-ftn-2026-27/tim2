using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Application.ClubReading;
using Social.Application.Clubs;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ClubReading;

public class ClubReadingQueryTests : BaseIntegrationTest
{
    public ClubReadingQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Clubs_of_all_owners_are_listed_with_name_description_and_images()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var clubs = await client.GetFromJsonAsync<PageResult<ClubDto>>("/api/social/clubs", JsonOptions);

        clubs!.TotalCount.Should().Be(ClubSeed.All.Length);
        clubs.Items.Should().Contain(club => club.Id == ClubSeed.HikingClub.Id);
        var otherOwnersClub = clubs.Items.Single(club => club.Id == ClubSeed.SecondExplorersCyclingClub.Id);
        otherOwnersClub.Name.Should().Be(ClubSeed.SecondExplorersCyclingClub.Name);
        otherOwnersClub.Description.Should().Be(ClubSeed.SecondExplorersCyclingClub.Description);
        otherOwnersClub.Images.Should().Equal(ClubSeed.SecondExplorersCyclingClub.Images);
    }

    [Fact]
    public async Task Joined_clubs_are_the_ones_the_user_joined_without_the_clubs_they_own()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = ClubSeed.All.Where(club => club.Members.Any(member => member.UserId == WellKnownUsers.Explorer)).Select(club => club.Id).ToList();

        var clubs = await client.GetFromJsonAsync<PageResult<ClubDto>>("/api/social/clubs/joined", JsonOptions);

        clubs!.TotalCount.Should().Be(expected.Count);
        clubs.Items.Select(club => club.Id).Should().BeEquivalentTo(expected);
        clubs.Items.Should().Contain(club => club.Id == ClubSeed.PhotographersWithTwoMembers.Id);
        clubs.Items.Should().NotContain(club => club.OwnerId == WellKnownUsers.Explorer);
        clubs.Items.Should().NotContain(club => club.Id == ClubSeed.SecondExplorersCyclingClub.Id);
    }

    // The emails are the ones IdentityReseed puts into the identity schema.
    [Fact]
    public async Task Club_shows_the_email_of_its_owner_and_that_the_user_is_a_member()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var club = await client.GetFromJsonAsync<ClubDetailsDto>($"/api/social/clubs/{ClubSeed.PhotographersWithTwoMembers.Id}", JsonOptions);

        club!.Name.Should().Be(ClubSeed.PhotographersWithTwoMembers.Name);
        club.OwnerEmail.Should().Be("second-explorer@test.com");
        club.IsMember.Should().BeTrue();
    }

    [Fact]
    public async Task Club_that_does_not_exist_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/clubs/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Members_of_a_club_are_shown_by_email_in_the_order_they_joined()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var members = await client.GetFromJsonAsync<PageResult<ClubMemberDto>>($"/api/social/clubs/{ClubSeed.PhotographersWithTwoMembers.Id}/members", JsonOptions);

        members!.TotalCount.Should().Be(ClubSeed.PhotographersWithTwoMembers.Members.Count);
        members.Items.Select(member => member.Email).Should().Equal("explorer@test.com", "third-explorer@test.com");
    }

    [Fact]
    public async Task Anonymous_user_cannot_list_clubs()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/social/clubs");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
