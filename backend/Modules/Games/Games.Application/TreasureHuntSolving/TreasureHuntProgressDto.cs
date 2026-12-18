namespace Games.Application.TreasureHuntSolving;

// MetersToRange is 0 inside the quiz range, and null when the player has no saved position.
// NotStarted and Expired leave the attempt fields null and Steps empty. InProgress and Completed fill StartedAt,
// ElapsedMinutes (the duration, once completed) and Steps; only InProgress fills DeadlineAt and only Completed fills
// CompletedAt and AwardedXp. ActiveLocationChallenge is filled only while a location challenge is the current one.
public sealed record TreasureHuntProgressDto(
    Guid TreasureHuntId,
    string Name,
    string Description,
    int Xp,
    int ChallengeCount,
    TreasureHuntProgressPhase Phase,
    int? MetersToRange,
    DateTime? StartedAt,
    DateTime? DeadlineAt,
    int? ElapsedMinutes,
    DateTime? CompletedAt,
    int? AwardedXp,
    List<TreasureHuntStepDto> Steps,
    HuntQuizProgressDto? Quiz,
    ActiveLocationChallengeDto? ActiveLocationChallenge);
