using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.LocationChallenges;

public sealed class LocationChallenge : AggregateRoot
{
    // Fixed by the system for every location challenge; kept in one place so it can become an administrator field later.
    public const int ActivationRangeInMeters = 10;
    // Fixed by the system: a player discovers a hidden point by standing at most this far from it.
    public const int DiscoveryRangeInMeters = 5;

    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 60;
    private const int MinimumXp = 1;
    private const int MaximumXp = 1000;

    private readonly List<HiddenPoint> _hiddenPoints = [];

    public string Name { get; private set; }
    public int Xp { get; private set; }
    public Location StartLocation { get; private set; }
    public LocationChallengeStatus Status { get; private set; }
    // Counts the publications; an attempt belongs to the current round when its round equals this one.
    public int CurrentRound { get; private set; }
    public IReadOnlyList<HiddenPoint> HiddenPoints => _hiddenPoints;

    private LocationChallenge()
    {
        Name = null!;
        StartLocation = null!;
    }

    public LocationChallenge(string name, int xp, Location startLocation, List<HiddenPoint> hiddenPoints)
        : base(Guid.NewGuid())
    {
        Validate(name, xp);
        var layout = new HiddenPointLayout(startLocation, hiddenPoints);

        Name = name.Trim();
        Xp = xp;
        StartLocation = layout.StartLocation;
        _hiddenPoints.AddRange(layout.HiddenPoints);
        Status = LocationChallengeStatus.Draft;
    }

    public void Update(string name, int xp, Location startLocation, List<HiddenPoint> hiddenPoints)
    {
        EnsureStatusIsOneOf(LocationChallengeStatus.Draft);

        Validate(name, xp);
        var layout = new HiddenPointLayout(startLocation, hiddenPoints);

        Name = name.Trim();
        Xp = xp;
        StartLocation = layout.StartLocation;
        _hiddenPoints.Clear();
        _hiddenPoints.AddRange(layout.HiddenPoints);
    }

    public void EnsureCanBeDeleted()
    {
        EnsureStatusIsOneOf(LocationChallengeStatus.Draft, LocationChallengeStatus.Archived);
    }

    public void Publish()
    {
        EnsureStatusIsOneOf(LocationChallengeStatus.Draft);

        Status = LocationChallengeStatus.Published;
        CurrentRound++;
    }

    public void Retire()
    {
        EnsureStatusIsOneOf(LocationChallengeStatus.Published);

        Status = LocationChallengeStatus.Retired;
    }

    public void Archive()
    {
        EnsureStatusIsOneOf(LocationChallengeStatus.Retired);

        Status = LocationChallengeStatus.Archived;
    }

    public void Repeat()
    {
        EnsureStatusIsOneOf(LocationChallengeStatus.Retired, LocationChallengeStatus.Archived);

        Status = LocationChallengeStatus.Draft;
    }

    public void EnsureCanBePlayed()
    {
        if (Status != LocationChallengeStatus.Published)
        {
            throw new DomainException("This location challenge is not available, so it cannot be played.");
        }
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

    private void EnsureStatusIsOneOf(params LocationChallengeStatus[] allowedStatuses)
    {
        if (!allowedStatuses.Contains(Status))
        {
            throw new DomainException($"This action is not allowed for a location challenge in the {Status} state.");
        }
    }

    private static void Validate(string name, int xp)
    {
        ValidateName(name);
        ValidateXp(xp);
    }

    private static void ValidateName(string name)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < MinimumNameLength || trimmedName.Length > MaximumNameLength)
        {
            throw new DomainException($"A location challenge name must have from {MinimumNameLength} to {MaximumNameLength} characters.");
        }
    }

    private static void ValidateXp(int xp)
    {
        if (xp < MinimumXp || xp > MaximumXp)
        {
            throw new DomainException($"A location challenge must carry from {MinimumXp} to {MaximumXp} XP.");
        }
    }
}
