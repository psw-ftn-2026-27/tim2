namespace Social.Contracts;

// The owner is included among MemberIds, so whoever counts the members or checks a membership
// does not have to add them.
public sealed record ClubSummary(Guid ClubId, string Name, Guid OwnerId, List<Guid> MemberIds);
