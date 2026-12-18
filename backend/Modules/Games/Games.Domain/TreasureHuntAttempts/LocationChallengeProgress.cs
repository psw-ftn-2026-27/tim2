using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

// The search of the current location challenge of a treasure hunt attempt. SearchRadiusInMeters is set by the activation.
public sealed record LocationChallengeProgress
{
    public int? SearchRadiusInMeters { get; private init; }
    // Ordinal numbers of the discovered hidden points, counted from 1.
    public List<int> DiscoveredPointNumbers { get; private init; }

    private LocationChallengeProgress()
    {
        DiscoveredPointNumbers = null!;
    }

    private LocationChallengeProgress(int? searchRadiusInMeters, List<int> discoveredPointNumbers)
    {
        SearchRadiusInMeters = searchRadiusInMeters;
        DiscoveredPointNumbers = discoveredPointNumbers;
    }

    public static LocationChallengeProgress NotActivated()
    {
        return new LocationChallengeProgress(null, []);
    }

    public LocationChallengeProgress Activate(HiddenPointLayout layout, Location position, int extraRadiusInMeters)
    {
        if (SearchRadiusInMeters is not null)
        {
            throw new DomainException("You have already activated this location challenge.");
        }
        if (!layout.IsWithinActivationRange(position))
        {
            throw new DomainException($"You are outside the activation range. Come within {HiddenPointLayout.ActivationRangeInMeters} m of the start location to activate it.");
        }

        return new LocationChallengeProgress(layout.SearchRadiusInMeters(extraRadiusInMeters), []);
    }

    // A position without points in range is an ordinary miss, so the discovered points stay the same.
    public LocationChallengeProgress WithDiscoveriesAt(HiddenPointLayout layout, Location position)
    {
        if (SearchRadiusInMeters is null)
        {
            throw new DomainException("Activate this location challenge before you check your position.");
        }

        var newNumbers = layout.PointNumbersWithinDiscoveryRange(position).Except(DiscoveredPointNumbers);
        return new LocationChallengeProgress(SearchRadiusInMeters, [.. DiscoveredPointNumbers, .. newNumbers]);
    }

    public bool IsSolved(HiddenPointLayout layout)
    {
        return DiscoveredPointNumbers.Count == layout.HiddenPoints.Count;
    }
}
