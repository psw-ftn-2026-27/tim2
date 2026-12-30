namespace Games.Application.TraitorPointLocking;

// What only the traitor sees in the task phase: how many locks are left and every point of the game.
public sealed record TraitorLockOptionsDto(int RemainingLocks, List<TraitorLockPointDto> Points);
