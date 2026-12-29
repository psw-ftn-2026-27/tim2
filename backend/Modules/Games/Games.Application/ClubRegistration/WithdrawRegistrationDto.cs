using Games.Domain.PeakConquests;

namespace Games.Application.ClubRegistration;

// LastSeenConquestStatus is the ConquestStatus of the registration the owner was looking at when withdrawing.
public sealed record WithdrawRegistrationDto(PeakConquestStatus LastSeenConquestStatus);
