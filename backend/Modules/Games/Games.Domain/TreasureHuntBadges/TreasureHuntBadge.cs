using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntBadges;

// Knows the treasure hunt only by its ID and keeps its name as it was at the award, so the badge outlives the hunt.
public sealed class TreasureHuntBadge : AggregateRoot
{
    public Guid PlayerId { get; private set; }
    public Guid TreasureHuntId { get; private set; }
    public string TreasureHuntName { get; private set; }
    public BadgePlace Place { get; private set; }
    public string Name { get; private set; }
    public DateTime AwardedAt { get; private set; }

    private TreasureHuntBadge()
    {
        TreasureHuntName = null!;
        Place = null!;
        Name = null!;
    }

    public TreasureHuntBadge(Guid playerId, Guid treasureHuntId, string treasureHuntName, BadgePlace place, DateTime awardedAt)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(treasureHuntName))
        {
            throw new DomainException("A badge needs the name of its treasure hunt.");
        }

        PlayerId = playerId;
        TreasureHuntId = treasureHuntId;
        TreasureHuntName = treasureHuntName.Trim();
        Place = place;
        Name = $"{place.NamePrefix()} – {TreasureHuntName}";
        AwardedAt = awardedAt;
    }
}
