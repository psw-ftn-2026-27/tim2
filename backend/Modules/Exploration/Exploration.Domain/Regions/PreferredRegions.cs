using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Regions;

// All regions of one tourist, because the limit, the unique names and the ban on overlapping
// can be checked only against the tourist's other regions.
public sealed class PreferredRegions : AggregateRoot
{
    private const int MaximumRegions = 5;

    private readonly List<PreferredRegion> _regions = [];

    public Guid TouristId { get; private set; }

    // The regions are in their own table, so without this change the row of the aggregate would stay the same
    // and its concurrency token would miss two simultaneous changes of the regions.
    public DateTime LastChangedAt { get; private set; }
    public IReadOnlyList<PreferredRegion> Regions => _regions;

    private PreferredRegions() { }

    public PreferredRegions(Guid touristId)
        : base(Guid.NewGuid())
    {
        TouristId = touristId;
        LastChangedAt = DateTime.UtcNow;
    }

    public void AddRegion(string name, RegionArea area)
    {
        if (_regions.Count >= MaximumRegions)
        {
            throw new DomainException($"A tourist can have at most {MaximumRegions} regions.");
        }
        EnsureFitsWith(_regions, name, area);

        _regions.Add(new PreferredRegion(name, area));
        LastChangedAt = DateTime.UtcNow;
    }

    public void ChangeRegion(Guid regionId, string name, RegionArea area)
    {
        var region = GetRegion(regionId);
        EnsureFitsWith(_regions.Where(other => other.Id != regionId), name, area);

        region.Change(name, area);
        LastChangedAt = DateTime.UtcNow;
    }

    public void RemoveRegion(Guid regionId)
    {
        _regions.Remove(GetRegion(regionId));
        LastChangedAt = DateTime.UtcNow;
    }

    // Null when the tourist has no such region.
    public RegionArea? FindArea(Guid regionId)
    {
        return _regions.FirstOrDefault(region => region.Id == regionId)?.Area;
    }

    private static void EnsureFitsWith(IEnumerable<PreferredRegion> others, string name, RegionArea area)
    {
        foreach (var other in others)
        {
            if (string.Equals(other.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException($"You already have a region named \"{other.Name}\".");
            }
            if (other.Area.Overlaps(area))
            {
                throw new DomainException($"The region overlaps with your region \"{other.Name}\".");
            }
        }
    }

    private PreferredRegion GetRegion(Guid regionId)
    {
        var region = _regions.FirstOrDefault(region => region.Id == regionId);
        if (region is null)
        {
            throw new NotFoundException($"Region {regionId} does not exist.");
        }
        return region;
    }
}
