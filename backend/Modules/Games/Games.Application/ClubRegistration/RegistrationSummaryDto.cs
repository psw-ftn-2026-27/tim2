using Games.Domain.PeakConquestRegistrations;

namespace Games.Application.ClubRegistration;

// One row of the registration list.
public sealed record RegistrationSummaryDto(
    Guid Id,
    string ConquestName,
    string ClubName,
    PeakConquestRegistrationState State,
    DateTime RegisteredAt);
