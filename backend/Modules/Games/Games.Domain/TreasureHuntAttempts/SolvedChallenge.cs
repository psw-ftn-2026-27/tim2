namespace Games.Domain.TreasureHuntAttempts;

// Index 0 is the quiz, and 1 to N are the location challenges in their order.
public sealed record SolvedChallenge
{
    public int Index { get; private init; }
    public DateTime SolvedAt { get; private init; }

    private SolvedChallenge() { }

    public SolvedChallenge(int index, DateTime solvedAt)
    {
        Index = index;
        SolvedAt = solvedAt;
    }
}
