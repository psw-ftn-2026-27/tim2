using Chat.Domain.ChatRooms;
using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Contracts;

namespace Chat.Application.ChatRooms;

// The one place that knows what a chat can be about. A new kind of chat (a tour, a challenge) is a new value
// of ChatKind and a new case here, which asks the module that owns the subject through its contract.
public sealed class ChatSubjects
{
    private const string NoSuchChat = "The chat does not exist.";

    private readonly ISocialApi _socialApi;
    private readonly IIdentityApi _identityApi;

    public ChatSubjects(ISocialApi socialApi, IIdentityApi identityApi)
    {
        _socialApi = socialApi;
        _identityApi = identityApi;
    }

    // The subject as the given user sees it, only when the user takes part in its chat.
    public async Task<ChatSubject> GetAsync(ChatKind kind, Guid subjectId, Guid userId)
    {
        var subject = kind switch
        {
            ChatKind.Club => await GetClubAsync(subjectId),
            ChatKind.Direct => await GetDirectAsync(userId, subjectId),
            _ => throw new NotFoundException(NoSuchChat)
        };
        subject.Access.EnsureParticipant(userId);

        return subject;
    }

    private async Task<ChatSubject> GetClubAsync(Guid clubId)
    {
        var club = await _socialApi.GetClubAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException(NoSuchChat);
        }

        var access = ChatAccess.Group(club.MemberIds, club.OwnerId);
        return new ChatSubject(ChatRoom.ClubKey(clubId), club.Name, access);
    }

    private async Task<ChatSubject> GetDirectAsync(Guid userId, Guid otherUserId)
    {
        var other = await _identityApi.GetExplorerAsync(otherUserId);
        if (other is null)
        {
            throw new NotFoundException(NoSuchChat);
        }

        var access = ChatAccess.Pair(userId, otherUserId);
        return new ChatSubject(ChatRoom.DirectKey(userId, otherUserId), other.Email, access);
    }
}
