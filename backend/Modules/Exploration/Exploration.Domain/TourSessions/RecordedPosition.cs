using Exploration.Domain.Locations;

namespace Exploration.Domain.TourSessions;

// One position of the tourist, recorded at a check during an active session.
public sealed record RecordedPosition
{
    public Location Location { get; private init; }
    public DateTime RecordedAt { get; private init; }

    private RecordedPosition()
    {
        Location = null!;
    }

    public RecordedPosition(Location location, DateTime recordedAt)
    {
        Location = location;
        RecordedAt = recordedAt;
    }
}
