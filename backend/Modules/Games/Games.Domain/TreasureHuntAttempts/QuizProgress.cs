using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

// The answers of the current pass through the treasure hunt quiz. Result is set by the last answer of the pass.
public sealed record QuizProgress
{
    public int AnsweredCount { get; private init; }
    public int CorrectCount { get; private init; }
    public QuizResult? Result { get; private init; }

    private QuizProgress() { }

    private QuizProgress(int answeredCount, int correctCount, QuizResult? result)
    {
        AnsweredCount = answeredCount;
        CorrectCount = correctCount;
        Result = result;
    }

    public static QuizProgress NotStarted()
    {
        return new QuizProgress(0, 0, null);
    }

    public QuizProgress WithAnswer(int questionIndex, bool isCorrect, int questionCount)
    {
        if (Result is not null)
        {
            throw new DomainException("You have answered every question of the quiz. Retry the quiz to answer again.");
        }
        if (questionIndex != AnsweredCount)
        {
            throw new DomainException("This question is not the current question of the quiz.");
        }

        var answeredCount = AnsweredCount + 1;
        var correctCount = isCorrect ? CorrectCount + 1 : CorrectCount;
        var result = answeredCount == questionCount ? new QuizResult(correctCount, questionCount) : null;
        return new QuizProgress(answeredCount, correctCount, result);
    }

    public bool IsSolved()
    {
        return Result is not null && Result.IsSolved();
    }
}
