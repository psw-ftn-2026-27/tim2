using Exploration.Domain.Locations;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Regions;

public sealed record RegionArea
{
    private const double MinimumRadiusKm = 1;
    private const double MaximumRadiusKm = 20;
    private const double MetersPerKilometer = 1000;

    public Location Center { get; private init; }
    public double RadiusKm { get; private init; }

    private RegionArea()
    {
        Center = null!;
    }

    public RegionArea(Location center, double radiusKm)
    {
        if (double.IsNaN(radiusKm) || radiusKm < MinimumRadiusKm || radiusKm > MaximumRadiusKm)
        {
            throw new DomainException($"A region requires a radius from {MinimumRadiusKm} to {MaximumRadiusKm} kilometres.");
        }

        Center = center;
        RadiusKm = radiusKm;
    }

    // Areas that only touch do not overlap.
    public bool Overlaps(RegionArea other)
    {
        var distanceKm = Center.DistanceInMetersTo(other.Center) / MetersPerKilometer;

        return distanceKm < RadiusKm + other.RadiusKm;
    }

    // A location on the edge is in the area. TourSearchFilters.ByFirstKeyPoint applies the same rule in the database,
    // so a change here must be made there too.
    public bool Contains(Location location)
    {
        return Center.DistanceInMetersTo(location) / MetersPerKilometer <= RadiusKm;
    }
}
