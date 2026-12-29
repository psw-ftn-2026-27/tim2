namespace Games.Domain.PeakConquests;

// How many badges a club has, counted by different easy and different medium peak conquests.
public sealed record ClubBadges(int Easy, int Medium);
