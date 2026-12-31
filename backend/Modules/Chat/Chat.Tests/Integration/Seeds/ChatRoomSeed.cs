using Chat.Domain.ChatRooms;
using Shared.Tests;
using Social.Tests.Integration.Seeds;

namespace Chat.Tests.Integration.Seeds;

internal static class ChatRoomSeed
{
    // The club of SecondExplorer with the members Explorer and ThirdExplorer.
    public static readonly ChatAccess ClubAccess =
        ChatAccess.Group([WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer], WellKnownUsers.SecondExplorer);

    public static readonly ChatRoom ClubRoomWithMutedThirdExplorer;
    public static readonly ChatRoom ExplorerAndSecondExplorerRoom =
        new(ChatRoom.DirectKey(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer));

    static ChatRoomSeed()
    {
        ClubRoomWithMutedThirdExplorer = new(ChatRoom.ClubKey(SocialReseed.PhotographersClubId));
        ClubRoomWithMutedThirdExplorer.Mute(WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer, ClubAccess);
        // The owner has read the chat between the two club messages, so the later one is unread for them.
        ClubRoomWithMutedThirdExplorer.MarkRead(
            WellKnownUsers.SecondExplorer, ClubAccess, new DateTime(2026, 12, 1, 10, 30, 0, DateTimeKind.Utc));
    }

    public static ChatRoom[] All => [ClubRoomWithMutedThirdExplorer, ExplorerAndSecondExplorerRoom];
}
