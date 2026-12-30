using System.Net;
using System.Net.Http.Json;
using Chat.Application.ChatRooms;
using Chat.Application.ConversationBrowsing;
using Chat.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Chat.Tests.Integration.ConversationBrowsing;

public class ConversationBrowsingQueryTests : BaseIntegrationTest
{
    private const string Conversations = "/api/chat/conversations?pageSize=100";

    public ConversationBrowsingQueryTests(ChatApiFactory factory) : base(factory) { }

    [Fact]
    public async Task A_member_sees_the_chat_of_their_club_with_its_newest_message()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var conversations = await client.GetFromJsonAsync<PageResult<ConversationDto>>(Conversations, JsonOptions);

        var club = conversations!.Items.Single(chat => chat.SubjectId == SocialReseed.PhotographersClubId);
        club.Kind.Should().Be(ChatKind.Club);
        club.LastText.Should().Be(ChatMessageSeed.MembersClubMessage.Text);
        conversations.Items.Should().NotContain(chat => chat.SubjectId == SocialReseed.ClubWithoutMembersId);
    }

    [Fact]
    public async Task A_club_is_listed_before_its_first_message_is_sent()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var conversations = await client.GetFromJsonAsync<PageResult<ConversationDto>>(Conversations, JsonOptions);

        conversations!.Items.Single(chat => chat.SubjectId == SocialReseed.ClubWithoutMembersId)
            .LastText.Should().BeNull();
    }

    [Fact]
    public async Task A_direct_chat_is_listed_under_the_email_of_the_other_user()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var conversations = await client.GetFromJsonAsync<PageResult<ConversationDto>>(Conversations, JsonOptions);

        var direct = conversations!.Items.Single(chat => chat.Kind == ChatKind.Direct
            && chat.SubjectId == WellKnownUsers.Explorer);
        direct.Title.Should().Be("explorer@test.com");
        direct.LastText.Should().Be(ChatMessageSeed.DirectMessage.Text);
    }

    [Fact]
    public async Task The_direct_chat_of_two_other_users_is_not_listed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var conversations = await client.GetFromJsonAsync<PageResult<ConversationDto>>(Conversations, JsonOptions);

        conversations!.Items.Should().NotContain(chat => chat.Kind == ChatKind.Direct
            && (chat.SubjectId == WellKnownUsers.Explorer || chat.SubjectId == WellKnownUsers.SecondExplorer));
    }

    [Fact]
    public async Task Messages_of_others_sent_after_the_user_last_read_the_chat_are_unread()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var conversations = await client.GetFromJsonAsync<PageResult<ConversationDto>>(Conversations, JsonOptions);
        var unread = await client.GetFromJsonAsync<UnreadCountDto>(
            "/api/chat/conversations/unread-count", JsonOptions);

        conversations!.Items.Single(chat => chat.SubjectId == SocialReseed.PhotographersClubId)
            .UnreadCount.Should().Be(1);
        unread!.Count.Should().Be(conversations.Items.Sum(chat => chat.UnreadCount));
    }

    [Fact]
    public async Task Own_messages_are_not_unread()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var conversations = await client.GetFromJsonAsync<PageResult<ConversationDto>>(Conversations, JsonOptions);

        conversations!.Items.Single(chat => chat.Kind == ChatKind.Direct
            && chat.SubjectId == WellKnownUsers.SecondExplorer).UnreadCount.Should().Be(0);
    }

    [Fact]
    public async Task People_are_found_by_a_part_of_their_name_without_the_one_who_searches()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var people = await client.GetFromJsonAsync<List<ChatUserDto>>("/api/chat/people?name=explorer", JsonOptions);

        people.Should().Contain(user => user.UserId == WellKnownUsers.SecondExplorer);
        people.Should().NotContain(user => user.UserId == WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task Someone_who_is_not_signed_in_has_no_list_of_chats()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Conversations);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
