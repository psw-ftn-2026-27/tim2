namespace Games.Domain.TreasureHuntAttempts;

public sealed record QuizResult
{
    public int Correct { get; private init; }
    public int Total { get; private init; }

    private QuizResult() { }

    public QuizResult(int correct, int total)
    {
        Correct = correct;
        Total = total;
    }

    // At least half of the answers are correct, counted without rounding.
    public bool IsSolved()
    {
        return Correct * 2 >= Total;
    }

    // Integer division rounds down, the same way as the percentage of a standalone quiz.
    public int Percentage()
    {
        return Correct * 100 / Total;
    }
}
