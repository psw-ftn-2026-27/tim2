using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestBrowsing;

// One row of the list of published peak conquests.
public sealed record PublishedPeakConquestSummaryDto(
    Guid Id,
    string Name,
    PeakConquestDifficulty Difficulty,
    int ChallengeCount);
