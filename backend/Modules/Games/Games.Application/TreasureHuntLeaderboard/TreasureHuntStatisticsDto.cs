namespace Games.Application.TreasureHuntLeaderboard;

// The percentage and the durations are null while no attempt is started; the durations count only completed attempts.
public sealed record TreasureHuntStatisticsDto(
    int StartedCount,
    int CompletedCount,
    int AbandonedCount,
    int? CompletedPercentage,
    int? FastestDurationInSeconds,
    int? AverageDurationInSeconds);
