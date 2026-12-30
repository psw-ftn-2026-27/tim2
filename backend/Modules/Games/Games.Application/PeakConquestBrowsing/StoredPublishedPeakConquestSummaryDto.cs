using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestBrowsing;

// One row as the read repository returns it, before its state for the club is known. RegistrationStatus is the one of the
// club's active or completed registration, or null when the club has neither or the list was not asked for a club.
public sealed record StoredPublishedPeakConquestSummaryDto(
    Guid Id,
    string Name,
    PeakConquestDifficulty Difficulty,
    int ChallengeCount,
    int SolvedByClubCount,
    PeakConquestRegistrationStatus? RegistrationStatus);
