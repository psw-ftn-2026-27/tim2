namespace Games.Application.TreasureHuntLeaderboard;

// One completed attempt as the read repository returns it, before the player is resolved through the Identity module.
public sealed record CompletedAttemptDto(
    Guid PlayerId,
    int DurationInSeconds,
    DateTime CompletedAt);
