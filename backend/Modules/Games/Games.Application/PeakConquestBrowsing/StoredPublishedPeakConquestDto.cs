using Games.Application.PeakConquests;
using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestBrowsing;

// The details as the read repository returns them, before the conquest gives its minimum team size.
public sealed record StoredPublishedPeakConquestDto(
    Guid Id,
    string Name,
    string Description,
    PeakConquestDifficulty Difficulty,
    List<PlayerPeakChallengeDto> Challenges);
