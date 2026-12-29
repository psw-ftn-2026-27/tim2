using Games.Domain.Locations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;

namespace Games.Tests.Integration.Seeds;

internal static class PeakConquestSeed
{
    private static readonly DateTime CreatedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    public static readonly PeakConquest DraftWithoutChallenges = new("Zimski vrhovi", "Tek započeto osvajanje, još bez izazova.", PeakConquestDifficulty.Hard, CreatedAt);
    public static readonly PeakConquest DraftReorderedWithOneMissingLocation;
    public static readonly PeakConquest CompleteDraft;
    public static readonly PeakConquest DraftWithTwoChallengesWithoutLocation;
    public static readonly PeakConquest Published;
    public static readonly PeakConquest Retired;

    static PeakConquestSeed()
    {
        // Added as start, viewpoint, summit, descent; the summit then moved in front of the viewpoint.
        DraftReorderedWithOneMissingLocation = new("Vrhovi Fruške gore", "Zajednički uspon u četiri etape.", PeakConquestDifficulty.Medium, CreatedAt);
        DraftReorderedWithOneMissingLocation.AddChallenge(new SocialChallengeContent("Okupljanje u podnožju", new TimeOnly(8, 0), TimeSpan.FromHours(1), 4, 100, 20, "Okupili ste se u podnožju.", new Location(45.1510, 19.7110)), CreatedAt.AddMinutes(1));
        DraftReorderedWithOneMissingLocation.AddChallenge(new SocialChallengeContent("Predah na vidikovcu", new TimeOnly(10, 0), TimeSpan.FromHours(2), 4, 150, 30, "Predahnuli ste zajedno.", null), CreatedAt.AddMinutes(2));
        DraftReorderedWithOneMissingLocation.AddChallenge(new SocialChallengeContent("Susret na vrhu", new TimeOnly(22, 0), TimeSpan.FromHours(4), 5, 200, 80, "Osvojili ste vrh.", new Location(45.1580, 19.7150)), CreatedAt.AddMinutes(3));
        DraftReorderedWithOneMissingLocation.AddChallenge(new SocialChallengeContent("Povratak u dolinu", new TimeOnly(16, 0), TimeSpan.FromMinutes(90), 3, 120, 25, "Vratili ste se zajedno.", new Location(45.1490, 19.7080)), CreatedAt.AddMinutes(4));
        DraftReorderedWithOneMissingLocation.MoveChallengeUp(DraftReorderedWithOneMissingLocation.Challenges[2].Id, CreatedAt.AddMinutes(5));

        CompleteDraft = new("Vrhovi Tare", "Uspon spreman za objavu.", PeakConquestDifficulty.Medium, CreatedAt);
        CompleteDraft.AddChallenge(new SocialChallengeContent("Polazak iz sela", new TimeOnly(8, 0), TimeSpan.FromHours(1), 4, 100, 20, "Krenuli ste zajedno.", new Location(43.9010, 19.5210)), CreatedAt.AddMinutes(1));
        CompleteDraft.AddChallenge(new SocialChallengeContent("Odmor kod izvora", new TimeOnly(10, 0), TimeSpan.FromHours(1), 4, 100, 20, "Odmorili ste se.", new Location(43.9060, 19.5260)), CreatedAt.AddMinutes(2));
        CompleteDraft.AddChallenge(new SocialChallengeContent("Vrh Tare", new TimeOnly(12, 0), TimeSpan.FromHours(1), 4, 100, 20, "Osvojili ste Taru.", new Location(43.9110, 19.5310)), CreatedAt.AddMinutes(3));

        DraftWithTwoChallengesWithoutLocation = new("Vrhovi Rtnja", "Uspon kome nedostaju lokacije.", PeakConquestDifficulty.Hard, CreatedAt);
        DraftWithTwoChallengesWithoutLocation.AddChallenge(new SocialChallengeContent("Podnožje Rtnja", new TimeOnly(8, 0), TimeSpan.FromHours(1), 4, 100, 20, "Krenuli ste zajedno.", null), CreatedAt.AddMinutes(1));
        DraftWithTwoChallengesWithoutLocation.AddChallenge(new SocialChallengeContent("Vrh Rtnja", new TimeOnly(12, 0), TimeSpan.FromHours(1), 4, 100, 20, "Osvojili ste Rtanj.", null), CreatedAt.AddMinutes(2));

        Published = new("Vrhovi Zlatibora", "Objavljeno osvajanje za nove klubove.", PeakConquestDifficulty.Easy, CreatedAt);
        Published.AddChallenge(new SocialChallengeContent("Polazak sa trga", new TimeOnly(9, 0), TimeSpan.FromHours(1), 4, 100, 20, "Krenuli ste zajedno.", new Location(43.7290, 19.7000)), CreatedAt.AddMinutes(1));
        Published.AddChallenge(new SocialChallengeContent("Predah kod spomenika", new TimeOnly(11, 0), TimeSpan.FromHours(1), 4, 100, 20, "Predahnuli ste.", new Location(43.7190, 19.7060)), CreatedAt.AddMinutes(2));
        Published.AddChallenge(new SocialChallengeContent("Vrh Čigote", new TimeOnly(13, 0), TimeSpan.FromHours(1), 4, 100, 20, "Osvojili ste Čigotu.", new Location(43.6560, 19.7650)), CreatedAt.AddMinutes(3));
        Published.Publish(Published.LastChangedAt);

        Retired = new("Vrhovi Kopaonika", "Osvajanje povučeno iz ponude.", PeakConquestDifficulty.Hard, CreatedAt);
        Retired.AddChallenge(new SocialChallengeContent("Okupljanje kod žičare", new TimeOnly(9, 0), TimeSpan.FromHours(1), 4, 100, 20, "Okupili ste se.", new Location(43.2860, 20.8110)), CreatedAt.AddMinutes(1));
        Retired.AddChallenge(new SocialChallengeContent("Predah na grebenu", new TimeOnly(11, 0), TimeSpan.FromHours(1), 4, 100, 20, "Predahnuli ste.", new Location(43.2780, 20.8190)), CreatedAt.AddMinutes(2));
        Retired.AddChallenge(new SocialChallengeContent("Pančićev vrh", new TimeOnly(13, 0), TimeSpan.FromHours(1), 4, 100, 20, "Osvojili ste Pančićev vrh.", new Location(43.2690, 20.8270)), CreatedAt.AddMinutes(3));
        Retired.Publish(Retired.LastChangedAt);
        Retired.Retire();
    }

    public static PeakConquest[] All => [DraftWithoutChallenges, DraftReorderedWithOneMissingLocation, CompleteDraft, DraftWithTwoChallengesWithoutLocation, Published, Retired];
}
