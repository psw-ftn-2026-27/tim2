using Chat.Domain.ChatMessages;
using Chat.Domain.ChatRooms;
using Shared.Tests;

namespace Chat.Tests.Integration.Seeds;

internal static class ChatMessageSeed
{
    public static readonly ChatMessage OwnersClubMessage = ChatRoomSeed.ClubRoomWithMutedThirdExplorer.Write(
        WellKnownUsers.SecondExplorer,
        "U subotu fotografišemo na keju.",
        ChatRoomSeed.ClubAccess,
        new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));

    public static readonly ChatMessage MembersClubMessage = ChatRoomSeed.ClubRoomWithMutedThirdExplorer.Write(
        WellKnownUsers.Explorer,
        "Stižem sa stativom.",
        ChatRoomSeed.ClubAccess,
        new DateTime(2026, 12, 1, 11, 0, 0, DateTimeKind.Utc));

    public static readonly ChatMessage DirectMessage = ChatRoomSeed.ExplorerAndSecondExplorerRoom.Write(
        WellKnownUsers.Explorer,
        "Da li ideš na turu u nedelju?",
        ChatAccess.Pair(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer),
        new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc));

    public static ChatMessage[] All => [OwnersClubMessage, MembersClubMessage, DirectMessage];
}
