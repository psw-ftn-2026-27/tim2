using Games.Domain.Quizzes;

namespace Games.Application.Quizzes;

public interface IQuizRepository
{
    Task<Quiz?> GetByIdAsync(Guid id);
    Task<List<Quiz>> GetPublishedWithLocationAsync();
    void Add(Quiz quiz);
    void Remove(Quiz quiz);
}
