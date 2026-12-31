using Chat.Domain.ChatMessages;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Chat.Domain.ChatRooms;

// One chat. Who may do what arrives with every action as ChatAccess, so the room is the same for every kind
// of chat. The messages are not part of it, because their number has no limit.
public sealed class ChatRoom : AggregateRoot
{
    public const string DirectKeyPrefix = "direct:";

    private readonly List<MutedUser> _mutedUsers = [];
    private readonly List<ReadMarker> _readMarkers = [];

    // Says which chat this is, for example the chat of one club.
    public string Key { get; private set; }
    public IReadOnlyList<MutedUser> MutedUsers => _mutedUsers;
    public IReadOnlyList<ReadMarker> ReadMarkers => _readMarkers;

    private ChatRoom()
    {
        Key = null!;
    }

    public ChatRoom(string key)
        : base(Guid.NewGuid())
    {
        Key = key;
    }

    public static string ClubKey(Guid clubId)
    {
        return $"club:{clubId}";
    }

    // The same key whichever of the two users opens the chat.
    public static string DirectKey(Guid userId, Guid otherUserId)
    {
        if (userId == otherUserId)
        {
            throw new DomainException("You cannot chat with yourself.");
        }

        return userId.CompareTo(otherUserId) < 0
            ? $"{DirectKeyPrefix}{userId}:{otherUserId}"
            : $"{DirectKeyPrefix}{otherUserId}:{userId}";
    }

    // The other user of a direct chat of this user, or null when the key belongs to any other chat.
    public static Guid? OtherDirectUser(string key, Guid userId)
    {
        if (!key.StartsWith(DirectKeyPrefix))
        {
            return null;
        }

        var userIds = key[DirectKeyPrefix.Length..].Split(':').Select(Guid.Parse).ToList();
        if (!userIds.Contains(userId))
        {
            return null;
        }

        return userIds.Single(id => id != userId);
    }

    public ChatMessage Write(Guid userId, string text, ChatAccess access, DateTime sentAt)
    {
        access.EnsureParticipant(userId);
        if (IsMuted(userId))
        {
            throw new DomainException("You are muted in this chat.");
        }

        return new ChatMessage(Id, userId, text, sentAt);
    }

    public void Mute(Guid userId, Guid mutedUserId, ChatAccess access)
    {
        EnsurePrivileged(userId, access);
        if (!access.IsParticipant(mutedUserId))
        {
            throw new DomainException("Only a participant of the chat can be muted.");
        }
        if (access.IsPrivileged(mutedUserId))
        {
            throw new DomainException("A privileged user cannot be muted.");
        }
        if (IsMuted(mutedUserId))
        {
            throw new DomainException("The user is already muted.");
        }

        _mutedUsers.Add(new MutedUser(mutedUserId));
    }

    public void Unmute(Guid userId, Guid mutedUserId, ChatAccess access)
    {
        EnsurePrivileged(userId, access);
        var mutedUser = _mutedUsers.SingleOrDefault(muted => muted.UserId == mutedUserId);
        if (mutedUser is null)
        {
            throw new DomainException("The user is not muted.");
        }

        _mutedUsers.Remove(mutedUser);
    }

    public void EnsureCanDelete(ChatMessage message, Guid userId, ChatAccess access)
    {
        access.EnsureParticipant(userId);
        if (message.RoomId != Id)
        {
            throw new NotFoundException($"Message {message.Id} does not exist.");
        }
        if (message.SenderId != userId && !access.IsPrivileged(userId))
        {
            throw new DomainException("You can delete only your own messages.");
        }
    }

    public void MarkRead(Guid userId, ChatAccess access, DateTime readAt)
    {
        access.EnsureParticipant(userId);
        var marker = _readMarkers.SingleOrDefault(read => read.UserId == userId);
        if (marker is null)
        {
            _readMarkers.Add(new ReadMarker(userId, readAt));
        }
        else
        {
            marker.MoveTo(readAt);
        }
    }

    // Null while the user has never read the chat.
    public DateTime? ReadAt(Guid userId)
    {
        return _readMarkers.SingleOrDefault(read => read.UserId == userId)?.ReadAt;
    }

    public bool IsMuted(Guid userId)
    {
        return _mutedUsers.Any(muted => muted.UserId == userId);
    }

    private static void EnsurePrivileged(Guid userId, ChatAccess access)
    {
        access.EnsureParticipant(userId);
        if (!access.IsPrivileged(userId))
        {
            throw new DomainException("Only a privileged user can mute others.");
        }
    }
}
