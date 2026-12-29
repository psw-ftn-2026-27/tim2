namespace Social.Application.ClubReading;

public sealed record ClubDetailsDto(
    Guid Id,
    Guid OwnerId,
    string OwnerEmail,
    string Name,
    string Description,
    List<string> Images,
    bool IsMember);
