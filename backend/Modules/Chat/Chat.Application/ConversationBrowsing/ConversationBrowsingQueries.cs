using Chat.Application.ChatRooms;
using Chat.Domain.ChatRooms;
using Identity.Contracts;
using Shared.Domain;
using Social.Contracts;

namespace Chat.Application.ConversationBrowsing;

public sealed class ConversationBrowsingQueries
{
    private const string UnknownUser = "Unknown user";
    private const int FoundPeopleLimit = 10;

    private readonly IConversationReadRepository _readRepository;
    private readonly ISocialApi _socialApi;
    private readonly IIdentityApi _identityApi;

    public ConversationBrowsingQueries(
        IConversationReadRepository readRepository, ISocialApi socialApi, IIdentityApi identityApi)
    {
        _readRepository = readRepository;
        _socialApi = socialApi;
        _identityApi = identityApi;
    }

    // Newest first; the chats without any message come last.
    public async Task<PageResult<ConversationDto>> GetMineAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var clubs = await _socialApi.GetClubsByParticipantAsync(userId);
        var clubKeys = clubs.Select(club => ChatRoom.ClubKey(club.ClubId)).ToList();
        var lastMessages = (await _readRepository.GetLastMessagesAsync(clubKeys, userId))
            .ToDictionary(message => message.RoomKey);
        var unread = (await _readRepository.CountUnreadAsync(clubKeys, userId))
            .ToDictionary(room => room.RoomKey, room => room.Count);

        // Every club of the user has a chat, also before its first message.
        var clubChats = clubs.Select(club =>
        {
            var key = ChatRoom.ClubKey(club.ClubId);
            var last = lastMessages.GetValueOrDefault(key);
            return new ConversationDto(
                ChatKind.Club, club.ClubId, club.Name, last?.Text, last?.SentAt, unread.GetValueOrDefault(key));
        });

        // A direct chat is listed once it has a message. Its title is filled in for the shown page only.
        var directChats = new List<ConversationDto>();
        foreach (var last in lastMessages.Values)
        {
            var otherUserId = ChatRoom.OtherDirectUser(last.RoomKey, userId);
            if (otherUserId is not null)
            {
                directChats.Add(new ConversationDto(
                    ChatKind.Direct, otherUserId.Value, string.Empty, last.Text, last.SentAt,
                    unread.GetValueOrDefault(last.RoomKey)));
            }
        }

        var all = clubChats.Concat(directChats)
            .OrderByDescending(chat => chat.LastSentAt)
            .ThenBy(chat => chat.Title)
            .ToList();
        var shown = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var otherUserIds = shown.Where(chat => chat.Kind == ChatKind.Direct).Select(chat => chat.SubjectId).ToList();
        var emails = (await _identityApi.GetExplorersByIdsAsync(otherUserIds))
            .ToDictionary(explorer => explorer.UserId, explorer => explorer.Email);
        var items = shown
            .Select(chat => chat.Kind == ChatKind.Direct
                ? chat with { Title = emails.GetValueOrDefault(chat.SubjectId, UnknownUser) }
                : chat)
            .ToList();

        return new PageResult<ConversationDto>(items, all.Count);
    }

    public async Task<UnreadCountDto> GetUnreadCountAsync(Guid userId)
    {
        var clubs = await _socialApi.GetClubsByParticipantAsync(userId);
        var clubKeys = clubs.Select(club => ChatRoom.ClubKey(club.ClubId)).ToList();
        var unread = await _readRepository.CountUnreadAsync(clubKeys, userId);

        return new UnreadCountDto(unread.Sum(room => room.Count));
    }

    public async Task<List<ChatUserDto>> SearchPeopleAsync(Guid userId, string? name)
    {
        // Every email contains the empty text, so an empty search would list everybody.
        if (string.IsNullOrWhiteSpace(name))
        {
            return [];
        }

        // A name is the part of the email before @, as on Social.
        var searchedName = name.Trim();
        var explorers = await _identityApi.SearchExplorersByEmailAsync(searchedName);

        return explorers
            .Where(explorer => explorer.UserId != userId
                && explorer.Email.Split('@')[0].Contains(searchedName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(explorer => explorer.Email)
            .Take(FoundPeopleLimit)
            .Select(explorer => new ChatUserDto(explorer.UserId, explorer.Email))
            .ToList();
    }
}
