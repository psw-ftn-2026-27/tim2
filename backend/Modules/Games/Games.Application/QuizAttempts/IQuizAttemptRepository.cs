using Games.Domain.QuizAttempts;

namespace Games.Application.QuizAttempts;

public interface IQuizAttemptRepository
{
    Task<QuizAttempt?> GetByQuizAndPlayerAsync(Guid quizId, Guid playerId);
    Task<List<QuizAttempt>> GetSolvedByPlayerSinceAsync(Guid playerId, DateTime since);
    void Add(QuizAttempt attempt);
}
