using Games.Domain.Locations;
using Shared.Domain.Exceptions;

namespace Games.Domain.HiddenPoints;

public sealed record HiddenPointLayout
{
    // Fixed by the system for every location challenge; kept in one place so it can become an administrator field later.
    public const int ActivationRangeInMeters = 10;
    // Fixed by the system: a player discovers a hidden point by standing at most this far from it.
    public const int DiscoveryRangeInMeters = 5;

    private const int MinimumHiddenPointCount = 1;
    private const int MaximumHiddenPointCount = 10;
    private const double MaximumDistanceFromStartInMeters = 1000;
    private const double MinimumDistanceFromStartInMeters = 20;
    private const double MinimumDistanceBetweenHiddenPointsInMeters = 20;

    private readonly List<HiddenPoint> _hiddenPoints = [];

    public Location StartLocation { get; private init; }
    public IReadOnlyList<HiddenPoint> HiddenPoints => _hiddenPoints;

    private HiddenPointLayout()
    {
        StartLocation = null!;
    }

    public HiddenPointLayout(Location startLocation, List<HiddenPoint> hiddenPoints)
    {
        ValidateStartLocation(startLocation);
        ValidateHiddenPointCount(hiddenPoints);
        ValidateDistancesFromStart(startLocation, hiddenPoints);
        ValidateDistancesBetweenHiddenPoints(hiddenPoints);

        StartLocation = startLocation;
        _hiddenPoints.AddRange(hiddenPoints);
    }

    public bool IsWithinActivationRange(Location position)
    {
        return StartLocation.DistanceInMetersTo(position) <= ActivationRangeInMeters;
    }

    // Numbers count from 1, in the order of HiddenPoints. Every point in range is returned, whatever the player has discovered.
    public List<int> PointNumbersWithinDiscoveryRange(Location position)
    {
        return Enumerable.Range(1, _hiddenPoints.Count)
            .Where(number => _hiddenPoints[number - 1].Location.DistanceInMetersTo(position) <= DiscoveryRangeInMeters)
            .ToList();
    }

    // The search area is centered on the start location, so it reaches the farthest hidden point plus the extra radius.
    // Rounded up, so a point on the edge stays inside the area.
    public int SearchRadiusInMeters(int extraRadiusInMeters)
    {
        var farthestDistance = _hiddenPoints.Max(point => point.Location.DistanceInMetersTo(StartLocation));
        return (int)Math.Ceiling(farthestDistance) + extraRadiusInMeters;
    }

    private static void ValidateStartLocation(Location startLocation)
    {
        if (startLocation is null)
        {
            throw new DomainException("A location challenge requires a start location.");
        }
    }

    private static void ValidateHiddenPointCount(List<HiddenPoint> hiddenPoints)
    {
        var hiddenPointCount = hiddenPoints?.Count ?? 0;
        if (hiddenPointCount < MinimumHiddenPointCount || hiddenPointCount > MaximumHiddenPointCount)
        {
            throw new DomainException($"A location challenge must have from {MinimumHiddenPointCount} to {MaximumHiddenPointCount} hidden points.");
        }
    }

    // A point is named by its ordinal number, counted from 1, so the administrator knows which one to fix.
    private static void ValidateDistancesFromStart(Location startLocation, List<HiddenPoint> hiddenPoints)
    {
        for (var index = 0; index < hiddenPoints.Count; index++)
        {
            var distance = hiddenPoints[index].Location.DistanceInMetersTo(startLocation);
            if (distance > MaximumDistanceFromStartInMeters)
            {
                throw new DomainException($"Hidden point {index + 1} is {distance:F0} m from the start location, but it can be at most {MaximumDistanceFromStartInMeters} m away.");
            }
            if (distance < MinimumDistanceFromStartInMeters)
            {
                throw new DomainException($"Hidden point {index + 1} is {distance:F0} m from the start location, but it must be at least {MinimumDistanceFromStartInMeters} m away.");
            }
        }
    }

    private static void ValidateDistancesBetweenHiddenPoints(List<HiddenPoint> hiddenPoints)
    {
        for (var first = 0; first < hiddenPoints.Count; first++)
        {
            for (var second = first + 1; second < hiddenPoints.Count; second++)
            {
                var distance = hiddenPoints[first].Location.DistanceInMetersTo(hiddenPoints[second].Location);
                if (distance < MinimumDistanceBetweenHiddenPointsInMeters)
                {
                    throw new DomainException($"Hidden points {first + 1} and {second + 1} are {distance:F0} m apart, but they must be at least {MinimumDistanceBetweenHiddenPointsInMeters} m apart.");
                }
            }
        }
    }
}
