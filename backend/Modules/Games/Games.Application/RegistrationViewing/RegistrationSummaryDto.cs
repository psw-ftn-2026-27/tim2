using Games.Domain.PeakConquestRegistrations;

namespace Games.Application.RegistrationViewing;

// One row of the registration list.
public sealed record RegistrationSummaryDto(
    Guid Id,
    string ConquestName,
    string ClubName,
    PeakConquestRegistrationState State,
    DateTime RegisteredAt);
