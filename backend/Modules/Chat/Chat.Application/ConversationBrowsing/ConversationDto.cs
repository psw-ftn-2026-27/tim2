using Chat.Application.ChatRooms;

namespace Chat.Application.ConversationBrowsing;

// One chat in the user's list. SubjectId is the club of a club chat and the other user of a direct one.
public sealed record ConversationDto(
    ChatKind Kind, Guid SubjectId, string Title, string? LastText, DateTime? LastSentAt, int UnreadCount);
