namespace Games.Application.RegistrationViewing;

// IsMember is false for a participant who has left the club since the registration.
public sealed record RegistrationParticipantDto(Guid UserId, string Email, bool IsMember);
