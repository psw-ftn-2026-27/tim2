using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestRegistrations;

// Difficulty is the one of the peak conquests that give the missing badges, not of the conquest the club registers for.
public sealed record MissingBadgesDto(int Count, PeakConquestDifficulty Difficulty);
