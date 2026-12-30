using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquestRegistrations;

// Who owns a club and who its members are at this moment. The members include the owner.
public sealed record ClubRoster
{
    private readonly IReadOnlyList<Guid> _memberIds;

    public Guid ClubId { get; }
    public Guid OwnerId { get; }

    public ClubRoster(Guid clubId, Guid ownerId, IReadOnlyList<Guid> memberIds)
    {
        ClubId = clubId;
        OwnerId = ownerId;
        _memberIds = memberIds;
    }

    public bool HasMember(Guid userId)
    {
        return _memberIds.Contains(userId);
    }

    public bool IsOwnedBy(Guid userId)
    {
        return OwnerId == userId;
    }

    // Someone else's club gets the same answer as a missing one.
    public void EnsureOwnedBy(Guid userId)
    {
        if (!IsOwnedBy(userId))
        {
            throw new NotFoundException($"Club {ClubId} does not exist.");
        }
    }
}
