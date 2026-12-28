using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// The durations, counts and the neighborhood radius of a Traitor game. They are not part of a social challenge;
// a game takes them when it is created and keeps them to the end, so a test can pass short values.
public sealed record TraitorGameSettings
{
    public static readonly TraitorGameSettings Default = new(
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(20),
        TimeSpan.FromSeconds(60),
        TimeSpan.FromMinutes(2),
        2,
        TimeSpan.FromMinutes(3),
        500);

    public TimeSpan OfferDuration { get; private init; }
    public TimeSpan TaskPhaseDuration { get; private init; }
    public TimeSpan LockDelay { get; private init; }
    public TimeSpan LockDuration { get; private init; }
    public int LockCount { get; private init; }
    public TimeSpan VotingDuration { get; private init; }
    public int NeighborhoodRadiusInMeters { get; private init; }

    private TraitorGameSettings() { }

    public TraitorGameSettings(
        TimeSpan offerDuration,
        TimeSpan taskPhaseDuration,
        TimeSpan lockDelay,
        TimeSpan lockDuration,
        int lockCount,
        TimeSpan votingDuration,
        int neighborhoodRadiusInMeters)
    {
        if (offerDuration <= TimeSpan.Zero || taskPhaseDuration <= TimeSpan.Zero || lockDuration <= TimeSpan.Zero || votingDuration <= TimeSpan.Zero)
        {
            throw new DomainException("The offer, the task phase, a lock and the voting must last longer than zero.");
        }
        if (lockDelay < TimeSpan.Zero || lockCount < 0)
        {
            throw new DomainException("The lock delay and the number of locks cannot be negative.");
        }
        if (neighborhoodRadiusInMeters <= 0)
        {
            throw new DomainException("The neighborhood radius must be longer than zero.");
        }

        OfferDuration = offerDuration;
        TaskPhaseDuration = taskPhaseDuration;
        LockDelay = lockDelay;
        LockDuration = lockDuration;
        LockCount = lockCount;
        VotingDuration = votingDuration;
        NeighborhoodRadiusInMeters = neighborhoodRadiusInMeters;
    }

    // A game lasts from its start through the task phase and the voting.
    public TimeSpan GameDuration()
    {
        return TaskPhaseDuration + VotingDuration;
    }
}
