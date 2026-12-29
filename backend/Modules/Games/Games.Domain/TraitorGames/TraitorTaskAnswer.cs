namespace Games.Domain.TraitorGames;

// The answer to a task. It is written once and never changes, so it is a value object of the task.
// IsCorrect is kept, so a later change of the quiz does not change the outcome of the game.
public sealed record TraitorTaskAnswer
{
    public int OptionIndex { get; private init; }
    public bool IsCorrect { get; private init; }

    private TraitorTaskAnswer() { }

    public TraitorTaskAnswer(int optionIndex, bool isCorrect)
    {
        OptionIndex = optionIndex;
        IsCorrect = isCorrect;
    }
}
