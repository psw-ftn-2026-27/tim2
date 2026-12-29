namespace Games.Application.ClubRegistration;

// One row of the registration list. IsActive is false once the conquest is archived.
public sealed record RegistrationSummaryDto(Guid Id, string ConquestName, string ClubName, bool IsActive);
