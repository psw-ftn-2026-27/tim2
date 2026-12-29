namespace Games.Domain.TraitorGames;

// Only an output of TraitorTaskAssignment: one question of a quiz that a player gets at the start of a game.
public sealed record TraitorAssignedTask(Guid PlayerId, Guid QuizId, int QuestionIndex);
