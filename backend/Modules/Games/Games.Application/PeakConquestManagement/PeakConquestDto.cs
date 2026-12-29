using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestManagement;

// Challenges are in the order of their numbers.
public sealed record PeakConquestDto(
    Guid Id,
    string Name,
    string Description,
    PeakConquestDifficulty Difficulty,
    PeakConquestStatus Status,
    DateTime LastChangedAt,
    List<PeakChallengeDto> Challenges);
