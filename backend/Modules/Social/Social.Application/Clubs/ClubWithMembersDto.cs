namespace Social.Application.Clubs;

// MemberIds holds only the stored members, so the owner is not among them.
public sealed record ClubWithMembersDto(Guid Id, Guid OwnerId, string Name, List<Guid> MemberIds);
