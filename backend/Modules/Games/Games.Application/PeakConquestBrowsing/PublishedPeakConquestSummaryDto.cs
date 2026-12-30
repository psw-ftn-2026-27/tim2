using Games.Application.PeakConquestRegistrations;
using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestBrowsing;

// One row of the list of published peak conquests. SolvedByClubCount counts every club that completed the conquest, even
// one that was deleted since. ClubState is null when the list was not asked for a club. MissingBadges is null unless
// ClubState is MissingBadges.
public sealed record PublishedPeakConquestSummaryDto(
    Guid Id,
    string Name,
    PeakConquestDifficulty Difficulty,
    int ChallengeCount,
    int SolvedByClubCount,
    ClubConquestState? ClubState,
    MissingBadgesDto? MissingBadges);
