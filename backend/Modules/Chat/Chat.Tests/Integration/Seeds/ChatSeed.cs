namespace Chat.Tests.Integration.Seeds;

internal static class ChatSeed
{
    public static object[] All => [.. ChatRoomSeed.All, .. ChatMessageSeed.All];
}
