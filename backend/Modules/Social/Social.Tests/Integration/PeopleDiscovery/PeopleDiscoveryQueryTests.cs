using System.Net.Http.Json;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Application.FollowRequests;
using Social.Application.PeopleDiscovery;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.PeopleDiscovery;

public class PeopleDiscoveryQueryTests : BaseIntegrationTest
{
    public PeopleDiscoveryQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Search_finds_explorers_by_name_with_how_they_are_connected_to_the_signed_in_user()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var users = await client.GetFromJsonAsync<PageResult<FoundUserDto>>(
            "/api/social/people/search?name=Explorer", JsonOptions);

        users!.Items.Should().BeEquivalentTo(
        [
            new FoundUserDto(WellKnownUsers.ThirdExplorer, "third-explorer", "third-explorer@test.com",
                FollowRelationshipState.Follow, null, true, 1, 1),
            new FoundUserDto(WellKnownUsers.SecondExplorer, "second-explorer", "second-explorer@test.com",
                FollowRelationshipState.Pending, FollowRequestSeed.ExplorerToSecondExplorerPending.Id, false, 0, 1)
        ]);
        users.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task People_followed_by_those_the_signed_in_user_follows_are_listed_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var users = await client.GetFromJsonAsync<PageResult<FoundUserDto>>(
            "/api/social/people/search?name=explorer", JsonOptions);

        users!.Items.Select(user => user.UserId).Should()
            .Equal(WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Search_does_not_look_at_the_part_of_the_email_after_the_name()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var users = await client.GetFromJsonAsync<PageResult<FoundUserDto>>(
            "/api/social/people/search?name=test", JsonOptions);

        users!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Empty_search_finds_nobody()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var users = await client.GetFromJsonAsync<PageResult<FoundUserDto>>(
            "/api/social/people/search?name=", JsonOptions);

        users!.Items.Should().BeEmpty();
        users.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Suggestions_leave_out_people_the_user_already_asked_to_follow()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var suggestions = await client.GetFromJsonAsync<List<FoundUserDto>>(
            "/api/social/people/suggestions", JsonOptions);

        suggestions!.Select(user => user.UserId).Should().Equal(WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public async Task People_who_share_more_clubs_with_the_user_are_suggested_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var suggestions = await client.GetFromJsonAsync<List<FoundUserDto>>(
            "/api/social/people/suggestions", JsonOptions);

        suggestions!.Select(user => user.UserId).Should()
            .Equal(WellKnownUsers.ThirdExplorer, WellKnownUsers.Explorer);
    }
}
