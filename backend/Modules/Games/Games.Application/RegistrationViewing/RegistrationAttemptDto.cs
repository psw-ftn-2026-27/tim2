namespace Games.Application.RegistrationViewing;

// The attempt in progress at the current challenge. JoinedUserIds are only the participants who count at this moment.
public sealed record RegistrationAttemptDto(List<Guid> JoinedUserIds, DateTime EndsAt);
