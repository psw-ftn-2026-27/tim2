using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestManagement;

// One row of the peak conquest list.
public sealed record PeakConquestSummaryDto(
    Guid Id,
    string Name,
    PeakConquestDifficulty Difficulty,
    PeakConquestStatus Status,
    int ChallengeCount,
    int ChallengeWithoutLocationCount);
