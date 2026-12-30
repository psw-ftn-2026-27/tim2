using Games.Application.QuizLocations;

namespace Games.Application.TraitorGamePlaying;

// A lock that has started, the same for every player. Neither who activated it nor who was in range is here. The
// name and the location stay empty only when the quiz no longer exists. IsActive tells whether it still lasts.
public sealed record TraitorStartedLockDto(Guid QuizId, string? Name, QuizLocationDto? Location, DateTime StartsAt, DateTime EndsAt, bool IsActive);
