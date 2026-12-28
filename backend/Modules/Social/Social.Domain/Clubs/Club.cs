using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.Clubs;

public sealed class Club : AggregateRoot
{
    public const int MaxNameLength = 200;

    public Guid OwnerId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public List<string> Images { get; private set; }
    private readonly List<ClubMember> _members = [];
    public IReadOnlyList<ClubMember> Members => _members;

    private Club()
    {
        Name = null!;
        Description = null!;
        Images = null!;
    }

    public Club(Guid ownerId, string name, string description, List<string>? images)
        : base(Guid.NewGuid())
    {
        ValidateContent(name, description, images);

        OwnerId = ownerId;
        Name = name.Trim();
        Description = description.Trim();
        Images = CopyTrimmed(images!);
    }

    public void Update(Guid userId, string name, string description, List<string>? images)
    {
        EnsureOwnedBy(userId);
        ValidateContent(name, description, images);

        Name = name.Trim();
        Description = description.Trim();
        Images = CopyTrimmed(images!);
    }

    public void Join(Guid userId, DateTime joinedAt)
    {
        if (userId == OwnerId)
        {
            throw new DomainException("The owner is already a member of their club.");
        }
        if (IsMember(userId))
        {
            throw new DomainException("You are already a member of this club.");
        }

        _members.Add(new ClubMember(userId, joinedAt));
    }

    public void Leave(Guid userId)
    {
        if (userId == OwnerId)
        {
            throw new DomainException("The owner cannot leave their club.");
        }
        var member = _members.SingleOrDefault(member => member.UserId == userId);
        if (member is null)
        {
            throw new DomainException("Only a member can leave a club.");
        }

        _members.Remove(member);
    }

    // The owner is not stored among the members, but is one.
    public bool IsMember(Guid userId)
    {
        return userId == OwnerId || _members.Any(member => member.UserId == userId);
    }

    public void EnsureOwnedBy(Guid userId)
    {
        if (OwnerId != userId)
        {
            throw new NotFoundException($"Club {Id} does not exist.");
        }
    }

    private static void ValidateContent(string name, string description, List<string>? images)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A club requires a name.");
        }
        if (name.Trim().Length > MaxNameLength)
        {
            throw new DomainException($"A club name can have at most {MaxNameLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A club requires a description.");
        }
        if (images is null || images.Count == 0)
        {
            throw new DomainException("A club requires at least one image.");
        }
        if (images.Any(string.IsNullOrWhiteSpace))
        {
            throw new DomainException("An image address cannot be blank.");
        }
    }

    private static List<string> CopyTrimmed(List<string> images)
    {
        return images.Select(image => image.Trim()).ToList();
    }
}
