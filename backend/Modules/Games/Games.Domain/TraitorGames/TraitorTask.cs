using Shared.Domain;

namespace Games.Domain.TraitorGames;

// One question of a quiz on the map that a player answers during the task phase.
public sealed class TraitorTask : Entity
{
    public Guid QuizId { get; private set; }
    public int QuestionIndex { get; private set; }

    private TraitorTask() { }

    internal TraitorTask(Guid quizId, int questionIndex)
        : base(Guid.NewGuid())
    {
        QuizId = quizId;
        QuestionIndex = questionIndex;
    }
}
