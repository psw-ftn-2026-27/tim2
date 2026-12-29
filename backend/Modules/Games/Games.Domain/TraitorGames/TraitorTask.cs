using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// One question of a quiz on the map that a player answers during the task phase.
public sealed class TraitorTask : Entity
{
    public Guid QuizId { get; private set; }
    public int QuestionIndex { get; private set; }
    // Empty until the player answers.
    public TraitorTaskAnswer? Answer { get; private set; }

    private TraitorTask() { }

    internal TraitorTask(Guid quizId, int questionIndex)
        : base(Guid.NewGuid())
    {
        QuizId = quizId;
        QuestionIndex = questionIndex;
    }

    // A task has only one answer, so once it has one it can be neither opened nor answered again.
    internal void EnsureIsNotAnswered()
    {
        if (Answer is not null)
        {
            throw new DomainException("You have already answered this task.");
        }
    }

    internal void RecordAnswer(TraitorTaskAnswer answer)
    {
        EnsureIsNotAnswered();
        Answer = answer;
    }
}
