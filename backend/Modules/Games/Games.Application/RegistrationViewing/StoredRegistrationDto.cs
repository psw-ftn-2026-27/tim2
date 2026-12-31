using Games.Domain.PeakConquests;

namespace Games.Application.RegistrationViewing;

// One registration as the read repository returns it, before its club is resolved through the Social module.
public sealed record StoredRegistrationDto(
    Guid Id,
    Guid ClubId,
    Guid ConquestId,
    string ConquestName,
    PeakConquestDifficulty ConquestDifficulty,
    PeakConquestStatus ConquestStatus,
    DateTime RegisteredAt);
