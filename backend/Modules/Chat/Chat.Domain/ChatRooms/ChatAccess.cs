using Shared.Domain.Exceptions;

namespace Chat.Domain.ChatRooms;

// Who takes part in a chat and who of them is privileged. The chat knows nothing else about its subject
// (a club, two users), so a new kind of chat only has to say these two things.
public sealed record ChatAccess
{
    public IReadOnlyList<Guid> ParticipantIds { get; }
    public IReadOnlyList<Guid> PrivilegedIds { get; }

    public ChatAccess(IEnumerable<Guid> participantIds, IEnumerable<Guid> privilegedIds)
    {
        PrivilegedIds = privilegedIds.Distinct().ToList();
        ParticipantIds = participantIds.Union(PrivilegedIds).ToList();
    }

    // Members of a group with one privileged owner, who takes part even when not listed among the members.
    public static ChatAccess Group(IEnumerable<Guid> memberIds, Guid ownerId)
    {
        return new ChatAccess(memberIds, [ownerId]);
    }

    // Two equal users, nobody is privileged.
    public static ChatAccess Pair(Guid userId, Guid otherUserId)
    {
        return new ChatAccess([userId, otherUserId], []);
    }

    public bool IsParticipant(Guid userId)
    {
        return ParticipantIds.Contains(userId);
    }

    public bool IsPrivileged(Guid userId)
    {
        return PrivilegedIds.Contains(userId);
    }

    public void EnsureParticipant(Guid userId)
    {
        if (!IsParticipant(userId))
        {
            throw new NotFoundException("The chat does not exist.");
        }
    }
}
