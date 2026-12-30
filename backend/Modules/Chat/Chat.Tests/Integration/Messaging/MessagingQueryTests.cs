using System.Net;
using System.Net.Http.Json;
using Chat.Application.ChatMessages;
using Chat.Application.Messaging;
using Chat.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Chat.Tests.Integration.Messaging;

public class MessagingQueryTests : BaseIntegrationTest
{
    public MessagingQueryTests(ChatApiFactory factory) : base(factory) { }

    private static string ClubChat(Guid clubId) => $"/api/chat/club/{clubId}";

    [Fact]
    public async Task A_member_reads_the_club_messages_newest_first_with_the_senders_emails()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var messages = await client.GetFromJsonAsync<PageResult<ChatMessageDto>>(
            $"{ClubChat(SocialReseed.PhotographersClubId)}/messages", JsonOptions);

        messages!.Items.Select(message => message.Id).Should().ContainInOrder(
            ChatMessageSeed.MembersClubMessage.Id, ChatMessageSeed.OwnersClubMessage.Id);
        messages.Items.Single(message => message.Id == ChatMessageSeed.OwnersClubMessage.Id)
            .SenderEmail.Should().Be("second-explorer@test.com");
    }

    [Fact]
    public async Task Someone_outside_the_club_cannot_read_its_chat()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync($"{ClubChat(SocialReseed.ClubWithoutMembersId)}/messages");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_other_user_sees_the_same_direct_messages_under_the_senders_email()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var chat = await client.GetFromJsonAsync<ChatDto>($"/api/chat/direct/{WellKnownUsers.Explorer}", JsonOptions);
        var messages = await client.GetFromJsonAsync<PageResult<ChatMessageDto>>(
            $"/api/chat/direct/{WellKnownUsers.Explorer}/messages", JsonOptions);

        chat!.Title.Should().Be("explorer@test.com");
        chat.IsPrivileged.Should().BeFalse();
        messages!.Items.Should().Contain(message => message.Id == ChatMessageSeed.DirectMessage.Id);
    }

    [Fact]
    public async Task The_owner_sees_who_is_muted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var chat = await client.GetFromJsonAsync<ChatDto>(ClubChat(SocialReseed.PhotographersClubId), JsonOptions);

        chat!.IsPrivileged.Should().BeTrue();
        chat.MutedUsers.Should().Contain(user => user.UserId == WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public async Task A_muted_member_is_told_so_and_does_not_see_the_list_of_muted_users()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var chat = await client.GetFromJsonAsync<ChatDto>(ClubChat(SocialReseed.PhotographersClubId), JsonOptions);

        chat!.IsMuted.Should().BeTrue();
        chat.MutedUsers.Should().BeEmpty();
    }
}
