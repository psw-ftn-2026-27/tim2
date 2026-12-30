using Shared.Domain;

namespace Chat.Domain.ChatRooms;

public sealed class MutedUser : Entity
{
    public Guid UserId { get; private set; }

    private MutedUser()
    {
    }

    public MutedUser(Guid userId) : base(Guid.NewGuid())
    {
        UserId = userId;
    }
}
