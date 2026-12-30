using Chat.Application.ChatRooms;

namespace Chat.Application.Messaging;

// MutedUsers is filled only for a privileged user.
public sealed record ChatDto(
    string Key, string Title, bool IsPrivileged, bool IsMuted, int UnreadCount, List<ChatUserDto> MutedUsers);
