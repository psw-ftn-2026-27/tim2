namespace Exploration.Domain.TourSessions;

// Points at the key point by ID, because the key point belongs to the Tour aggregate.
public sealed record KeyPointCompletion
{
    public Guid KeyPointId { get; private init; }
    public DateTime CompletedAt { get; private init; }
    // The duration of the session when the key point was reached. Key points reached before it was kept
    // have none, and none is made up for them.
    public TimeSpan? ActiveDurationAtCompletion { get; private init; }

    private KeyPointCompletion() { }

    public KeyPointCompletion(Guid keyPointId, DateTime completedAt, TimeSpan activeDurationAtCompletion)
    {
        KeyPointId = keyPointId;
        CompletedAt = completedAt;
        ActiveDurationAtCompletion = activeDurationAtCompletion;
    }
}
