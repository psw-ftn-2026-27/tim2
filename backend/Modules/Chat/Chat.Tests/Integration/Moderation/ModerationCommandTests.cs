using System.Net;
using Chat.Infrastructure.Persistence;
using Chat.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Chat.Tests.Integration.Moderation;

public class ModerationCommandTests : BaseIntegrationTest
{
    public ModerationCommandTests(ChatApiFactory factory) : base(factory) { }

    private static string Muted(Guid userId) => $"/api/chat/club/{SocialReseed.PhotographersClubId}/muted/{userId}";

    [Fact]
    public async Task The_owner_mutes_a_member()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync(Muted(WellKnownUsers.Explorer), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await MutedUserIdsAsync()).Should().Contain(WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task A_member_cannot_mute_the_owner()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync(Muted(WellKnownUsers.SecondExplorer), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await MutedUserIdsAsync()).Should().NotContain(WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task The_owner_lets_a_muted_member_write_again()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.DeleteAsync(Muted(WellKnownUsers.ThirdExplorer));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await MutedUserIdsAsync()).Should().NotContain(WellKnownUsers.ThirdExplorer);
    }

    private async Task<List<Guid>> MutedUserIdsAsync()
    {
        using var db = Factory.CreateContext<ChatDbContext>();
        var room = await db.ChatRooms.SingleAsync(room => room.Id == ChatRoomSeed.ClubRoomWithMutedThirdExplorer.Id);
        return room.MutedUsers.Select(muted => muted.UserId).ToList();
    }
}
