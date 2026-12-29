using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// The rule that spans the game and the quiz: a task is opened and answered only within the range of its quiz.
// The quiz's state is not checked, because a quiz retired after the start stays a task to the end of the game.
// Solving a task makes no quiz attempt and does not depend on one.
public sealed class TraitorTaskSolver
{
    public Question Open(TraitorGame game, Quiz quiz, Location position, Guid playerId, DateTime now)
    {
        EnsureIsWithinRange(quiz, position);
        var questionIndex = game.OpenTask(playerId, quiz.Id, now);
        if (questionIndex >= quiz.Questions.Count)
        {
            throw new DomainException("The quiz of this task no longer has its question.");
        }

        return quiz.Questions[questionIndex];
    }

    // A rejected answer, out of range or with an option that does not exist, leaves the task without an answer.
    public void Answer(TraitorGame game, Quiz quiz, Location position, Guid playerId, int optionIndex, DateTime now)
    {
        EnsureIsWithinRange(quiz, position);
        var questionIndex = game.OpenTask(playerId, quiz.Id, now);
        var isCorrect = quiz.IsCorrect(questionIndex, optionIndex);

        game.AnswerTask(playerId, quiz.Id, new TraitorTaskAnswer(optionIndex, isCorrect), now);
    }

    private static void EnsureIsWithinRange(Quiz quiz, Location position)
    {
        if (!quiz.IsWithinRange(position.Latitude, position.Longitude))
        {
            throw new DomainException("You are outside the range of this task. Come closer to solve it.");
        }
    }
}
