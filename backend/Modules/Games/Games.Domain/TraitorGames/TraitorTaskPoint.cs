using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// Only an input for the start of a game: a quiz and the indexes of its questions in the order they are handed out.
public sealed record TraitorTaskPoint
{
    public Guid QuizId { get; }
    public IReadOnlyList<int> QuestionIndexes { get; }

    public TraitorTaskPoint(Guid quizId, IReadOnlyList<int> questionIndexes)
    {
        if (questionIndexes is null || questionIndexes.Count == 0)
        {
            throw new DomainException("A task point needs at least one question.");
        }

        QuizId = quizId;
        QuestionIndexes = questionIndexes;
    }
}
