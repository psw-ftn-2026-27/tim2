namespace Games.Application.TreasureHuntBadges;

// TreasureHuntExists is false once the treasure hunt is deleted, so the badge is shown without a link to its leaderboard.
public sealed record TreasureHuntBadgeDto(
    string Name,
    string ImageKey,
    int Place,
    string TreasureHuntName,
    DateTime AwardedAt,
    Guid TreasureHuntId,
    bool TreasureHuntExists);
