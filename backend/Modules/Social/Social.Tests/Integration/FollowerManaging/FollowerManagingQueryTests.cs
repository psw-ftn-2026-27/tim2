using System.Net.Http.Json;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Application.FollowerManaging;
using Social.Application.FollowRequests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.FollowerManaging;

public class FollowerManagingQueryTests : BaseIntegrationTest
{
    // The made-up users of the seed are not in module Identity, so they have no email.
    private const string UnknownUser = "Unknown user";

    public FollowerManagingQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Followers_are_shown_with_the_relationship_from_the_signed_in_user_to_them()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var followers = await client.GetFromJsonAsync<PageResult<FollowerDto>>(
            "/api/social/follow-requests/followers", JsonOptions);

        followers!.Items.Should().ContainEquivalentOf(
            new FollowerDto(FollowRequestSeed.FollowedUser, FollowRelationshipState.Following,
                FollowRequestSeed.FollowedUserAcceptedByExplorer.Id, null) { Email = UnknownUser });
        followers.Items.Should().ContainEquivalentOf(
            new FollowerDto(FollowRequestSeed.PendingFollower, FollowRelationshipState.Pending,
                FollowRequestSeed.PendingFollowerAcceptedByExplorer.Id,
                FollowRequestSeed.ExplorerToPendingFollowerPending.Id) { Email = UnknownUser });
        followers.Items.Should().ContainEquivalentOf(
            new FollowerDto(FollowRequestSeed.NotFollowedFollower, FollowRelationshipState.Follow,
                FollowRequestSeed.NotFollowedFollowerAcceptedByExplorer.Id, null) { Email = UnknownUser });
    }

    [Fact]
    public async Task Followers_are_shown_with_their_email()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var followers = await client.GetFromJsonAsync<PageResult<FollowerDto>>(
            "/api/social/follow-requests/followers", JsonOptions);

        followers!.Items.Should().Contain(follower =>
            follower.UserId == WellKnownUsers.ThirdExplorer && follower.Email == "third-explorer@test.com");
    }

    [Fact]
    public async Task Followed_users_are_shown_with_their_email()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var following = await client.GetFromJsonAsync<PageResult<FollowedUserDto>>(
            "/api/social/follow-requests/following", JsonOptions);

        following!.Items.Should().Contain(followed =>
            followed.UserId == WellKnownUsers.Explorer && followed.Email == "explorer@test.com");
    }

    [Fact]
    public async Task Removed_follower_is_not_among_the_followers_of_the_receiver()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var followers = await client.GetFromJsonAsync<PageResult<FollowerDto>>(
            "/api/social/follow-requests/followers", JsonOptions);

        followers!.Items.Should().NotContain(follower => follower.UserId == WellKnownUsers.Administrator);
        followers.Items.Should().Contain(follower => follower.UserId == FollowRequestSeed.NotFollowedFollower);
    }

    [Fact]
    public async Task Receiver_who_removed_a_follower_is_not_among_the_users_that_follower_follows()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var following = await client.GetFromJsonAsync<PageResult<FollowedUserDto>>(
            "/api/social/follow-requests/following", JsonOptions);

        following!.Items.Should().NotContain(followed => followed.UserId == FollowRequestSeed.FormerlyFollowedUser);
        following.Items.Should().Contain(followed => followed.UserId == FollowRequestSeed.FollowedUser);
    }

    [Fact]
    public async Task Receiver_who_removed_a_follower_stays_among_the_followers_of_that_follower_with_follow_state()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var followers = await client.GetFromJsonAsync<PageResult<FollowerDto>>(
            "/api/social/follow-requests/followers", JsonOptions);

        followers!.Items.Should().ContainEquivalentOf(
            new FollowerDto(FollowRequestSeed.FormerlyFollowedUser, FollowRelationshipState.Follow,
                FollowRequestSeed.FormerlyFollowedUserAcceptedByExplorer.Id, null) { Email = UnknownUser });
    }

    [Fact]
    public async Task Unfollowed_user_is_not_among_the_followed_users()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var following = await client.GetFromJsonAsync<PageResult<FollowedUserDto>>(
            "/api/social/follow-requests/following", JsonOptions);

        following!.Items.Should().NotContain(followed => followed.UserId == FollowRequestSeed.UnfollowedUser);
        following.Items.Should().Contain(followed => followed.UserId == FollowRequestSeed.FollowedUser);
    }

    [Fact]
    public async Task Unfollowed_user_stays_among_the_followers_with_follow_state()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var followers = await client.GetFromJsonAsync<PageResult<FollowerDto>>(
            "/api/social/follow-requests/followers", JsonOptions);

        followers!.Items.Should().ContainEquivalentOf(
            new FollowerDto(FollowRequestSeed.UnfollowedUser, FollowRelationshipState.Follow,
                FollowRequestSeed.UnfollowedUserAcceptedByExplorer.Id, null) { Email = UnknownUser });
    }
}
