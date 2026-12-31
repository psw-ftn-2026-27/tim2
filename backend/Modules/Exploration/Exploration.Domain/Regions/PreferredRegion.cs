using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Regions;

public sealed class PreferredRegion : Entity
{
    public string Name { get; private set; }
    public RegionArea Area { get; private set; }

    private PreferredRegion()
    {
        Name = null!;
        Area = null!;
    }

    internal PreferredRegion(string name, RegionArea area)
        : base(Guid.NewGuid())
    {
        Validate(name);

        Name = name.Trim();
        Area = area;
    }

    internal void Change(string name, RegionArea area)
    {
        Validate(name);

        Name = name.Trim();
        Area = area;
    }

    private static void Validate(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A region requires a name.");
        }
    }
}
