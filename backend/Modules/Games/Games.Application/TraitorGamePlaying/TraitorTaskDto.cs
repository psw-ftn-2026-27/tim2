using Games.Application.QuizLocations;

namespace Games.Application.TraitorGamePlaying;

// The location stays empty only when the quiz no longer exists.
public sealed record TraitorTaskDto(Guid QuizId, QuizLocationDto? Location);
