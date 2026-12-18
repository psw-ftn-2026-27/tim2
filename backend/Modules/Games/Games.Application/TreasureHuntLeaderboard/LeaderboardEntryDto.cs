namespace Games.Application.TreasureHuntLeaderboard;

// Player is the masked email of the player, so a full email never leaves the server.
public sealed record LeaderboardEntryDto(
    int Place,
    string Player,
    int DurationInSeconds,
    DateTime CompletedAt,
    bool IsCurrentPlayer);
