using Games.Application.QuizLocations;

namespace Games.Application.TraitorGamePlaying;

// What the view of a game shows of the quiz of a task.
public sealed record TraitorTaskQuizDto(Guid QuizId, string Name, QuizLocationDto Location);
