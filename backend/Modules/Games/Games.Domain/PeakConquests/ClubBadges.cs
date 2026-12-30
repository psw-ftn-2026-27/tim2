namespace Games.Domain.PeakConquests;

// How many badges a club has, counted by different easy and different medium peak conquests, and what it still needs
// for a harder one.
public sealed record ClubBadges
{
    private const int EasyBadgesForMedium = 3;
    private const int MediumBadgesForHard = 5;

    public int Easy { get; }
    public int Medium { get; }

    // completedDifficulties has the difficulty of every conquest the club has completed, one for each conquest.
    public ClubBadges(IReadOnlyList<PeakConquestDifficulty> completedDifficulties)
    {
        Easy = completedDifficulties.Count(difficulty => difficulty == PeakConquestDifficulty.Easy);
        Medium = completedDifficulties.Count(difficulty => difficulty == PeakConquestDifficulty.Medium);
    }

    // What the club still lacks for a conquest of this difficulty, or null when it lacks nothing.
    public BadgeShortage? MissingFor(PeakConquestDifficulty difficulty)
    {
        return difficulty switch
        {
            PeakConquestDifficulty.Medium when Easy < EasyBadgesForMedium =>
                new BadgeShortage(EasyBadgesForMedium - Easy, PeakConquestDifficulty.Easy),
            PeakConquestDifficulty.Hard when Medium < MediumBadgesForHard =>
                new BadgeShortage(MediumBadgesForHard - Medium, PeakConquestDifficulty.Medium),
            _ => null
        };
    }

    // The difficulties for which the club lacks no badges.
    public List<PeakConquestDifficulty> AllowedDifficulties()
    {
        return Enum.GetValues<PeakConquestDifficulty>().Where(difficulty => MissingFor(difficulty) is null).ToList();
    }
}
