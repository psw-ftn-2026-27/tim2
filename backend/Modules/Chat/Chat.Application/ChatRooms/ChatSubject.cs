using Chat.Domain.ChatRooms;

namespace Chat.Application.ChatRooms;

public sealed record ChatSubject(string RoomKey, string Title, ChatAccess Access);
