using Games.Domain.Locations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;

namespace Games.Tests.Integration.Seeds;

internal static class PeakConquestSeed
{
    private static readonly DateTime CreatedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    public static readonly PeakConquest DraftWithoutChallenges = new("Zimski vrhovi", "Tek započeto osvajanje, još bez izazova.", PeakConquestDifficulty.Hard, CreatedAt);
    public static readonly PeakConquest DraftReorderedWithOneMissingLocation;

    static PeakConquestSeed()
    {
        // Added as start, viewpoint, summit, descent; the summit then moved in front of the viewpoint.
        DraftReorderedWithOneMissingLocation = new("Vrhovi Fruške gore", "Zajednički uspon u četiri etape.", PeakConquestDifficulty.Medium, CreatedAt);
        DraftReorderedWithOneMissingLocation.AddChallenge(new SocialChallengeContent("Okupljanje u podnožju", new TimeOnly(8, 0), TimeSpan.FromHours(1), 4, 100, 20, "Okupili ste se u podnožju.", new Location(45.1510, 19.7110)), CreatedAt.AddMinutes(1));
        DraftReorderedWithOneMissingLocation.AddChallenge(new SocialChallengeContent("Predah na vidikovcu", new TimeOnly(10, 0), TimeSpan.FromHours(2), 4, 150, 30, "Predahnuli ste zajedno.", null), CreatedAt.AddMinutes(2));
        DraftReorderedWithOneMissingLocation.AddChallenge(new SocialChallengeContent("Susret na vrhu", new TimeOnly(22, 0), TimeSpan.FromHours(4), 5, 200, 80, "Osvojili ste vrh.", new Location(45.1580, 19.7150)), CreatedAt.AddMinutes(3));
        DraftReorderedWithOneMissingLocation.AddChallenge(new SocialChallengeContent("Povratak u dolinu", new TimeOnly(16, 0), TimeSpan.FromMinutes(90), 3, 120, 25, "Vratili ste se zajedno.", new Location(45.1490, 19.7080)), CreatedAt.AddMinutes(4));
        DraftReorderedWithOneMissingLocation.MoveChallengeUp(DraftReorderedWithOneMissingLocation.Challenges[2].Id, CreatedAt.AddMinutes(5));
    }

    public static PeakConquest[] All => [DraftWithoutChallenges, DraftReorderedWithOneMissingLocation];
}
