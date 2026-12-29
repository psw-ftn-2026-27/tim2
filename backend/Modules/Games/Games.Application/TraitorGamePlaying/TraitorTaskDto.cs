using Games.Application.QuizLocations;

namespace Games.Application.TraitorGamePlaying;

// The name and the location stay empty only when the quiz no longer exists. IsCorrect is empty until the player
// answers. MetersToRange is how much closer the player must come, 0 within the range, and empty without a saved
// position or without the quiz.
public sealed record TraitorTaskDto(Guid QuizId, string? Name, QuizLocationDto? Location, bool? IsCorrect, int? MetersToRange);
