namespace Games.Application.TreasureHuntSolving;

// Expired means the player's latest attempt was abandoned because its deadline passed, so the player can start again.
public enum TreasureHuntProgressPhase
{
    NotStarted,
    InProgress,
    Completed,
    Expired
}
