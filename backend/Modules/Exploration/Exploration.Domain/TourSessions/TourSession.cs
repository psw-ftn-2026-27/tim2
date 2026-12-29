using Exploration.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourSessions;

public sealed class TourSession : AggregateRoot
{
    // An abandoned session can be resumed for this long after it was abandoned (P1). The resume command and
    // the queries that offer resuming both use it, so they never disagree.
    public static readonly TimeSpan ResumeWindow = TimeSpan.FromDays(7);

    private readonly List<KeyPointCompletion> _completedKeyPoints = [];
    private readonly List<RecordedPosition> _recordedPositions = [];

    public Guid TouristId { get; private set; }
    public Guid TourId { get; private set; }
    public TourSessionStatus Status { get; private set; }
    public DateTime StartedAt { get; private set; }
    public Location StartPosition { get; private set; }
    public DateTime? AbandonedAt { get; private set; }
    public DateTime? LastActivityAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public IReadOnlyList<KeyPointCompletion> CompletedKeyPoints => _completedKeyPoints;
    public IReadOnlyList<RecordedPosition> RecordedPositions => _recordedPositions;
    public double TraveledMeters { get; private set; }
    // A resumed session is active in several periods. The finished periods add up here, and the current
    // one runs from ActiveSince, so the duration covers only the time the session was active (P7).
    public TimeSpan AccumulatedActiveDuration { get; private set; }
    public DateTime ActiveSince { get; private set; }

    private TourSession()
    {
        StartPosition = null!;
    }

    public TourSession(Guid touristId, Guid tourId, Location startPosition)
        : base(Guid.NewGuid())
    {
        TouristId = touristId;
        TourId = tourId;
        Status = TourSessionStatus.Active;
        StartedAt = DateTime.UtcNow;
        StartPosition = startPosition;
        ActiveSince = StartedAt;
        AccumulatedActiveDuration = TimeSpan.Zero;
    }

    public void Abandon()
    {
        EnsureActive("Only an active tour can be left.");

        var now = DateTime.UtcNow;
        Status = TourSessionStatus.Abandoned;
        AbandonedAt = now;
        AccumulatedActiveDuration += now - ActiveSince;
    }

    // Only an abandoned session resumes, and only within the resume window after it was abandoned (P1).
    // The reached key points, the recorded positions and the traveled distance stay (P4). The resume position
    // starts the record again without adding the distance from the position before abandoning. The current
    // time is a parameter, so the 7-day rule can be tested.
    public void Resume(Location position, DateTime now)
    {
        if (Status != TourSessionStatus.Abandoned)
        {
            throw new DomainException("Only a tour you have left can be resumed.");
        }
        if (now - AbandonedAt!.Value > ResumeWindow)
        {
            throw new DomainException($"A tour can be resumed only within {ResumeWindow.Days} days of leaving it.");
        }

        Status = TourSessionStatus.Active;
        ActiveSince = now;
        _recordedPositions.Add(new RecordedPosition(position, now));
        LastActivityAt = now;
    }

    // A position is recorded only while the session is active (P1). The traveled distance grows by the distance
    // from the previous recorded position, so it stays the sum over consecutive positions (P8).
    public void RecordActivity(Location position)
    {
        EnsureActive("Arrival can be checked only on an active tour.");

        var now = DateTime.UtcNow;
        if (_recordedPositions.Count > 0)
        {
            TraveledMeters += _recordedPositions[^1].Location.DistanceInMetersTo(position);
        }
        _recordedPositions.Add(new RecordedPosition(position, now));
        LastActivityAt = now;
    }

    public void CompleteKeyPoint(Guid keyPointId, bool isLast)
    {
        EnsureActive("A key point can be reached only on an active tour.");

        var now = DateTime.UtcNow;
        _completedKeyPoints.Add(new KeyPointCompletion(keyPointId, now));

        if (isLast)
        {
            Status = TourSessionStatus.Completed;
            CompletedAt = now;
            AccumulatedActiveDuration += now - ActiveSince;
        }
    }

    private void EnsureActive(string message)
    {
        if (Status != TourSessionStatus.Active)
        {
            throw new DomainException(message);
        }
    }
}
