using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestRegistrations;

// The badge the club got for completing a conquest. Difficulty is the one of that conquest.
public sealed record ClubBadgeDto(string ConquestName, PeakConquestDifficulty Difficulty, DateTime AwardedAt);
