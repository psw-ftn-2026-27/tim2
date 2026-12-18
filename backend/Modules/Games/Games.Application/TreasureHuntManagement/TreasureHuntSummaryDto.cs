using Games.Domain.TreasureHunts;

namespace Games.Application.TreasureHuntManagement;

// One row of the treasure hunt list. ChallengeCount counts the quiz and the location challenges.
public sealed record TreasureHuntSummaryDto(
    Guid Id,
    string Name,
    TreasureHuntStatus Status,
    int ChallengeCount);
