using Games.Domain.PeakConquests;

namespace Games.Application.ClubRegistration;

// LastSeenConquestStatus and LastSeenSolvedChallengeCount are the ConquestStatus and the SolvedChallengeCount of the
// registration the owner was looking at when withdrawing.
public sealed record WithdrawRegistrationDto(PeakConquestStatus LastSeenConquestStatus, int LastSeenSolvedChallengeCount);
