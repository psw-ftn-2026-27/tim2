namespace Games.Domain.PeakConquests;

// How many more badges a club needs, and from peak conquests of which difficulty.
public sealed record BadgeShortage(int Count, PeakConquestDifficulty Difficulty);
