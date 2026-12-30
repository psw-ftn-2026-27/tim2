using Games.Application.PeakConquests;
using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestBrowsing;

// MinimumTeamSize is the fewest participants a club may register with. Challenges are in the order of their numbers.
public sealed record PublishedPeakConquestDto(
    Guid Id,
    string Name,
    string Description,
    PeakConquestDifficulty Difficulty,
    int MinimumTeamSize,
    List<PlayerPeakChallengeDto> Challenges);
