namespace Chat.Application.ConversationBrowsing;

public sealed record LastMessageDto(string RoomKey, string Text, DateTime SentAt);
