using Exploration.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourSessions;

public sealed class TourSession : AggregateRoot
{
    // An abandoned session can be resumed for this long after it was abandoned (P1). The resume command and
    // the queries that offer resuming both use it, so they never disagree.
    public static readonly TimeSpan ResumeWindow = TimeSpan.FromDays(7);
    // A longer gap between two checks counts only this long, so the time the tourist was not walking the tour
    // stays out of the duration (P6).
    public static readonly TimeSpan LongestCountedGap = TimeSpan.FromMinutes(5);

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
    // The duration of the session in every status. It grows with each check and with abandoning, by the gap
    // since the last activity, at most LongestCountedGap per gap (P6). The pause before a resume is never added.
    public TimeSpan AccumulatedActiveDuration { get; private set; }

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
        AccumulatedActiveDuration = TimeSpan.Zero;
    }

    // The current time is a parameter, so the 5-minute rule can be tested (P6).
    public void Abandon(DateTime now)
    {
        EnsureActive("Only an active tour can be left.");

        AddGapSinceLastActivity(now);
        Status = TourSessionStatus.Abandoned;
        AbandonedAt = now;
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
        _recordedPositions.Add(new RecordedPosition(position, now));
        // The gap of the next check is measured from now, so the pause since abandoning is not added (P6).
        LastActivityAt = now;
    }

    // A position is recorded only while the session is active (P1). The traveled distance grows by the distance
    // from the previous recorded position, so it stays the sum over consecutive positions (P8). The duration grows
    // by the gap since the last activity, at most LongestCountedGap (P6).
    public void RecordActivity(Location position, DateTime now)
    {
        EnsureActive("Arrival can be checked only on an active tour.");

        if (_recordedPositions.Count > 0)
        {
            TraveledMeters += _recordedPositions[^1].Location.DistanceInMetersTo(position);
        }
        _recordedPositions.Add(new RecordedPosition(position, now));
        AddGapSinceLastActivity(now);
        LastActivityAt = now;
    }

    // Reaching a key point adds nothing to the duration, because the check in the same request already added
    // the gap. The key point keeps the duration so far, so the time between key points leaves out the pauses.
    // The current time is a parameter, so a check uses one time for the activity and for the key point.
    public void CompleteKeyPoint(Guid keyPointId, bool isLast, DateTime now)
    {
        EnsureActive("A key point can be reached only on an active tour.");

        _completedKeyPoints.Add(new KeyPointCompletion(keyPointId, now, AccumulatedActiveDuration));

        if (isLast)
        {
            Status = TourSessionStatus.Completed;
            CompletedAt = now;
        }
    }

    // The first check measures the gap from the start of the session (P6).
    private void AddGapSinceLastActivity(DateTime now)
    {
        var gap = now - (LastActivityAt ?? StartedAt);
        AccumulatedActiveDuration += gap > LongestCountedGap ? LongestCountedGap : gap;
    }

    private void EnsureActive(string message)
    {
        if (Status != TourSessionStatus.Active)
        {
            throw new DomainException(message);
        }
    }
}
