using System.Net;
using System.Net.Http.Json;
using Chat.Application.Messaging;
using Chat.Domain.ChatRooms;
using Chat.Infrastructure.Persistence;
using Chat.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Chat.Tests.Integration.Messaging;

public class MessagingCommandTests : BaseIntegrationTest
{
    public MessagingCommandTests(ChatApiFactory factory) : base(factory) { }

    private static string ClubMessages(Guid clubId) => $"/api/chat/club/{clubId}/messages";

    [Fact]
    public async Task A_members_message_is_stored_and_announced_to_everyone_in_the_club()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var deliveriesBefore = Factory.Delivery.Deliveries.Count;

        var response = await client.PostAsJsonAsync(
            ClubMessages(SocialReseed.PhotographersClubId), new SendMessageDto("Ponesite kabanice."));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var db = Factory.CreateContext<ChatDbContext>();
        var stored = await db.ChatMessages.SingleAsync(message => message.Text == "Ponesite kabanice.");
        stored.SenderId.Should().Be(WellKnownUsers.Explorer);
        stored.RoomId.Should().Be(ChatRoomSeed.ClubRoomWithMutedThirdExplorer.Id);
        var delivery = Factory.Delivery.Deliveries.Skip(deliveriesBefore).Should().ContainSingle().Subject;
        delivery.Chat.Key.Should().Be(ChatRoomSeed.ClubRoomWithMutedThirdExplorer.Key);
        delivery.UserIds.Should().BeEquivalentTo(
            [WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer]);
    }

    [Fact]
    public async Task Reading_a_chat_is_remembered_and_announced_only_to_the_reader()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var deliveriesBefore = Factory.Delivery.Deliveries.Count;

        var response = await client.PostAsync(
            $"/api/chat/club/{SocialReseed.PhotographersClubId}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var db = Factory.CreateContext<ChatDbContext>();
        var room = await db.ChatRooms.SingleAsync(room => room.Id == ChatRoomSeed.ClubRoomWithMutedThirdExplorer.Id);
        room.ReadAt(WellKnownUsers.Explorer).Should().NotBeNull();
        var delivery = Factory.Delivery.Deliveries.Skip(deliveriesBefore).Should().ContainSingle().Subject;
        delivery.UserIds.Should().Equal(WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task The_first_message_between_two_users_opens_their_room()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsJsonAsync(
            $"/api/chat/direct/{WellKnownUsers.SecondExplorer}/messages", new SendMessageDto("Zdravo!"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var db = Factory.CreateContext<ChatDbContext>();
        var key = ChatRoom.DirectKey(WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer);
        var room = await db.ChatRooms.SingleAsync(room => room.Key == key);
        (await db.ChatMessages.SingleAsync(message => message.RoomId == room.Id)).Text.Should().Be("Zdravo!");
    }

    [Fact]
    public async Task A_signed_out_user_cannot_send_a_message()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ClubMessages(SocialReseed.PhotographersClubId), new SendMessageDto("Zdravo"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_administrator_cannot_send_a_message()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(
            ClubMessages(SocialReseed.PhotographersClubId), new SendMessageDto("Zdravo"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Someone_outside_the_club_cannot_send_a_message_to_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var before = Factory.CreateContext<ChatDbContext>();
        var countBefore = await before.ChatMessages.CountAsync();

        var response = await client.PostAsJsonAsync(
            ClubMessages(SocialReseed.ClubWithoutMembersId), new SendMessageDto("Zdravo"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var db = Factory.CreateContext<ChatDbContext>();
        (await db.ChatMessages.CountAsync()).Should().Be(countBefore);
    }

    [Fact]
    public async Task A_muted_member_cannot_send_a_message()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var before = Factory.CreateContext<ChatDbContext>();
        var countBefore = await before.ChatMessages.CountAsync();

        var response = await client.PostAsJsonAsync(
            ClubMessages(SocialReseed.PhotographersClubId), new SendMessageDto("Zdravo"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var db = Factory.CreateContext<ChatDbContext>();
        (await db.ChatMessages.CountAsync()).Should().Be(countBefore);
    }

    [Fact]
    public async Task The_club_owner_deletes_a_members_message()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var messageId = ChatMessageSeed.MembersClubMessage.Id;

        var response = await client.DeleteAsync($"{ClubMessages(SocialReseed.PhotographersClubId)}/{messageId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var db = Factory.CreateContext<ChatDbContext>();
        (await db.ChatMessages.AnyAsync(message => message.Id == messageId)).Should().BeFalse();
    }

    [Fact]
    public async Task A_member_cannot_delete_the_owners_message()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var messageId = ChatMessageSeed.OwnersClubMessage.Id;

        var response = await client.DeleteAsync($"{ClubMessages(SocialReseed.PhotographersClubId)}/{messageId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var db = Factory.CreateContext<ChatDbContext>();
        (await db.ChatMessages.AnyAsync(message => message.Id == messageId)).Should().BeTrue();
    }
}
