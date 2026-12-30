using Chat.Application.ChatMessages;
using Chat.Application.ChatRooms;
using Identity.Contracts;
using Shared.Domain;

namespace Chat.Application.Messaging;

public sealed class MessagingQueries
{
    private const string UnknownUser = "Unknown user";

    private readonly ChatSubjects _subjects;
    private readonly IChatRoomRepository _roomRepository;
    private readonly IChatMessageReadRepository _messageReadRepository;
    private readonly IIdentityApi _identityApi;

    public MessagingQueries(
        ChatSubjects subjects,
        IChatRoomRepository roomRepository,
        IChatMessageReadRepository messageReadRepository,
        IIdentityApi identityApi)
    {
        _subjects = subjects;
        _roomRepository = roomRepository;
        _messageReadRepository = messageReadRepository;
        _identityApi = identityApi;
    }

    // The room is loaded because who is muted is the state of the aggregate (IsMuted).
    public async Task<ChatDto> GetChatAsync(ChatKind kind, Guid subjectId, Guid userId)
    {
        var subject = await _subjects.GetAsync(kind, subjectId, userId);
        var room = await _roomRepository.GetByKeyAsync(subject.RoomKey);
        var isPrivileged = subject.Access.IsPrivileged(userId);

        List<Guid> mutedIds = [];
        if (room is not null && isPrivileged)
        {
            mutedIds = room.MutedUsers.Select(muted => muted.UserId).ToList();
        }
        var emails = await GetEmailsAsync(mutedIds);
        var mutedUsers = mutedIds
            .Select(mutedId => new ChatUserDto(mutedId, emails.GetValueOrDefault(mutedId, UnknownUser)))
            .OrderBy(user => user.Email)
            .ToList();

        var unreadCount = room is null
            ? 0
            : await _messageReadRepository.CountUnreadAsync(room.Id, userId, room.ReadAt(userId));

        return new ChatDto(
            subject.RoomKey, subject.Title, isPrivileged, room?.IsMuted(userId) ?? false, unreadCount, mutedUsers);
    }

    public async Task<PageResult<ChatMessageDto>> GetMessagesAsync(
        ChatKind kind, Guid subjectId, Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var subject = await _subjects.GetAsync(kind, subjectId, userId);
        var room = await _roomRepository.GetByKeyAsync(subject.RoomKey);
        if (room is null)
        {
            return new PageResult<ChatMessageDto>([], 0);
        }

        var messages = await _messageReadRepository.GetByRoomAsync(room.Id, page, pageSize);
        var emails = await GetEmailsAsync(messages.Items.Select(message => message.SenderId).Distinct());
        var items = messages.Items
            .Select(message => message with { SenderEmail = emails.GetValueOrDefault(message.SenderId, UnknownUser) })
            .ToList();

        return new PageResult<ChatMessageDto>(items, messages.TotalCount);
    }

    private async Task<Dictionary<Guid, string>> GetEmailsAsync(IEnumerable<Guid> userIds)
    {
        var emails = new Dictionary<Guid, string>();
        // Identity answers for at most 100 IDs at once.
        foreach (var chunk in userIds.Chunk(100))
        {
            foreach (var explorer in await _identityApi.GetExplorersByIdsAsync(chunk))
            {
                emails[explorer.UserId] = explorer.Email;
            }
        }

        return emails;
    }
}
