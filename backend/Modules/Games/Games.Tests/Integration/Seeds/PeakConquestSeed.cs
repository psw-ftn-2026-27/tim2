using Games.Domain.Locations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;

namespace Games.Tests.Integration.Seeds;

internal static class PeakConquestSeed
{
    private static readonly DateTime CreatedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    // A window start is local time in Belgrade, so the windows that are open while the tests run start an hour before
    // the current local time (to the minute).
    private static readonly DateTime BelgradeNow = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Belgrade");
    private static readonly TimeOnly OpenNowStart = new TimeOnly(BelgradeNow.Hour, BelgradeNow.Minute).AddHours(-1);

    public static readonly PeakConquest DraftWithoutChallenges = new("Zimski vrhovi", "Tek započeto osvajanje, još bez izazova.", PeakConquestDifficulty.Hard, CreatedAt);
    public static readonly PeakConquest DraftReorderedWithOneMissingLocation;
    public static readonly PeakConquest CompleteDraft;
    public static readonly PeakConquest DraftWithTwoChallengesWithoutLocation;
    public static readonly PeakConquest Published;
    public static readonly PeakConquest PublishedMedium;
    public static readonly PeakConquest Retired;
    public static readonly PeakConquest PublishedForTeamOfThree;
    public static readonly PeakConquest PublishedWithRegisteredPhotographers;
    public static readonly PeakConquest RetiredWithRegisteredPhotographers;
    public static readonly PeakConquest ArchivedWithRegisteredPhotographers;
    public static readonly PeakConquest PublishedWithWithdrawnPhotographers;
    public static readonly PeakConquest PublishedOpenNow;
    public static readonly PeakConquest PublishedOpenNowForTwoClubs;
    public static readonly PeakConquest RetiredWithChallengeSolvedInNovember;
    public static readonly PeakConquest PublishedCompletedBySailors;
    public static readonly PeakConquest RetiredCompletedBySailorsAndPhotographers;
    public static readonly PeakConquest ArchivedCompletedBySailors;
    public static readonly PeakConquest PublishedMediumForTeamOfTwo;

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

        PublishedMedium = new("Vrhovi Suve planine", "Objavljeno osvajanje za klubove sa bedževima.", PeakConquestDifficulty.Medium, CreatedAt);
        PublishedMedium.AddChallenge(new SocialChallengeContent("Polazak sa Bojaninih voda", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(43.2200, 22.1100)), CreatedAt.AddMinutes(1));
        PublishedMedium.AddChallenge(new SocialChallengeContent("Predah na sedlu Devojački grob", new TimeOnly(11, 0), TimeSpan.FromHours(1), 3, 100, 20, "Predahnuli ste.", new Location(43.2000, 22.1400)), CreatedAt.AddMinutes(2));
        PublishedMedium.AddChallenge(new SocialChallengeContent("Vrh Trem", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste Trem.", new Location(43.1800, 22.1700)), CreatedAt.AddMinutes(3));
        PublishedMedium.Publish(PublishedMedium.LastChangedAt);

        Retired = new("Vrhovi Kopaonika", "Osvajanje povučeno iz ponude.", PeakConquestDifficulty.Hard, CreatedAt);
        Retired.AddChallenge(new SocialChallengeContent("Okupljanje kod žičare", new TimeOnly(9, 0), TimeSpan.FromHours(1), 4, 100, 20, "Okupili ste se.", new Location(43.2860, 20.8110)), CreatedAt.AddMinutes(1));
        Retired.AddChallenge(new SocialChallengeContent("Predah na grebenu", new TimeOnly(11, 0), TimeSpan.FromHours(1), 4, 100, 20, "Predahnuli ste.", new Location(43.2780, 20.8190)), CreatedAt.AddMinutes(2));
        Retired.AddChallenge(new SocialChallengeContent("Pančićev vrh", new TimeOnly(13, 0), TimeSpan.FromHours(1), 4, 100, 20, "Osvojili ste Pančićev vrh.", new Location(43.2690, 20.8270)), CreatedAt.AddMinutes(3));
        Retired.Publish(Retired.LastChangedAt);
        Retired.Retire();

        // The five below are easy and need three participants, as many as the photographers' club of module Social has.
        PublishedForTeamOfThree = new("Vrhovi Stare planine", "Osvajanje za male klubove.", PeakConquestDifficulty.Easy, CreatedAt);
        PublishedForTeamOfThree.AddChallenge(new SocialChallengeContent("Polazak iz Toplog Dola", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(43.3400, 22.6700)), CreatedAt.AddMinutes(1));
        PublishedForTeamOfThree.AddChallenge(new SocialChallengeContent("Predah kod vodopada", new TimeOnly(11, 0), TimeSpan.FromHours(1), 3, 100, 20, "Predahnuli ste.", new Location(43.3450, 22.6750)), CreatedAt.AddMinutes(2));
        PublishedForTeamOfThree.AddChallenge(new SocialChallengeContent("Vrh Midžor", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(43.3500, 22.6800)), CreatedAt.AddMinutes(3));
        PublishedForTeamOfThree.Publish(PublishedForTeamOfThree.LastChangedAt);

        PublishedWithRegisteredPhotographers = new("Vrhovi Zlatara", "Osvajanje na koje je klub prijavljen.", PeakConquestDifficulty.Easy, CreatedAt);
        PublishedWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Polazak iz Nove Varoši", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(43.4000, 19.8200)), CreatedAt.AddMinutes(1));
        PublishedWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Predah kod jezera", new TimeOnly(11, 0), TimeSpan.FromHours(1), 3, 100, 20, "Predahnuli ste.", new Location(43.4050, 19.8250)), CreatedAt.AddMinutes(2));
        PublishedWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Golo brdo", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(43.4100, 19.8300)), CreatedAt.AddMinutes(3));
        PublishedWithRegisteredPhotographers.Publish(PublishedWithRegisteredPhotographers.LastChangedAt);

        RetiredWithRegisteredPhotographers = new("Vrhovi Golije", "Povučeno osvajanje na koje je klub prijavljen.", PeakConquestDifficulty.Easy, CreatedAt);
        RetiredWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Polazak iz Ivanjice", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(43.3300, 20.2700)), CreatedAt.AddMinutes(1));
        RetiredWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Predah na proplanku", new TimeOnly(11, 0), TimeSpan.FromHours(1), 3, 100, 20, "Predahnuli ste.", new Location(43.3350, 20.2750)), CreatedAt.AddMinutes(2));
        RetiredWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Jankov kamen", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(43.3400, 20.2800)), CreatedAt.AddMinutes(3));
        RetiredWithRegisteredPhotographers.Publish(RetiredWithRegisteredPhotographers.LastChangedAt);
        RetiredWithRegisteredPhotographers.Retire();

        ArchivedWithRegisteredPhotographers = new("Vrhovi Povlena", "Arhivirano osvajanje na koje je klub bio prijavljen.", PeakConquestDifficulty.Easy, CreatedAt);
        ArchivedWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Polazak iz Valjeva", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(44.1400, 19.7100)), CreatedAt.AddMinutes(1));
        ArchivedWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Predah na sedlu", new TimeOnly(11, 0), TimeSpan.FromHours(1), 3, 100, 20, "Predahnuli ste.", new Location(44.1450, 19.7150)), CreatedAt.AddMinutes(2));
        ArchivedWithRegisteredPhotographers.AddChallenge(new SocialChallengeContent("Mali Povlen", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(44.1500, 19.7200)), CreatedAt.AddMinutes(3));
        ArchivedWithRegisteredPhotographers.Publish(ArchivedWithRegisteredPhotographers.LastChangedAt);
        ArchivedWithRegisteredPhotographers.Retire();
        ArchivedWithRegisteredPhotographers.Archive();

        PublishedWithWithdrawnPhotographers = new("Vrhovi Maljena", "Objavljeno osvajanje od kog je klub odustao.", PeakConquestDifficulty.Easy, CreatedAt);
        PublishedWithWithdrawnPhotographers.AddChallenge(new SocialChallengeContent("Polazak sa Divčibara", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Napred zajedno.", new Location(44.1000, 19.9900)), CreatedAt.AddMinutes(1));
        PublishedWithWithdrawnPhotographers.AddChallenge(new SocialChallengeContent("Predah kod vidikovca", new TimeOnly(11, 0), TimeSpan.FromHours(1), 3, 100, 20, "Napred zajedno.", new Location(44.1050, 19.9950)), CreatedAt.AddMinutes(2));
        PublishedWithWithdrawnPhotographers.AddChallenge(new SocialChallengeContent("Kraljev sto", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Napred zajedno.", new Location(44.1100, 20.0000)), CreatedAt.AddMinutes(3));
        PublishedWithWithdrawnPhotographers.Publish(PublishedWithWithdrawnPhotographers.LastChangedAt);

        // The challenges of the next two stand where the seeded position of ThirdExplorer is (the Synagogue).
        PublishedOpenNow = new("Vrhovi Avale", "Osvajanje čiji su izazovi sada otvoreni.", PeakConquestDifficulty.Easy, CreatedAt);
        PublishedOpenNow.AddChallenge(new SocialChallengeContent("Okupljanje ispod Avale", OpenNowStart, TimeSpan.FromHours(3), 2, 50, 20, "Prva etapa je iza vas.", new Location(45.2559, 19.8413)), CreatedAt.AddMinutes(1));
        PublishedOpenNow.AddChallenge(new SocialChallengeContent("Predah pod Avalom", OpenNowStart, TimeSpan.FromHours(3), 3, 50, 25, "Druga etapa je iza vas.", new Location(45.2559, 19.8413)), CreatedAt.AddMinutes(2));
        PublishedOpenNow.AddChallenge(new SocialChallengeContent("Vrh Avale", OpenNowStart, TimeSpan.FromHours(3), 2, 50, 30, "Osvojili ste Avalu.", new Location(45.2559, 19.8413)), CreatedAt.AddMinutes(3));
        PublishedOpenNow.Publish(PublishedOpenNow.LastChangedAt);

        PublishedOpenNowForTwoClubs = new("Vrhovi Kosmaja", "Osvajanje na kom su dve ekipe istovremeno.", PeakConquestDifficulty.Easy, CreatedAt);
        PublishedOpenNowForTwoClubs.AddChallenge(new SocialChallengeContent("Okupljanje ispod Kosmaja", OpenNowStart, TimeSpan.FromHours(3), 2, 50, 35, "Krenuli ste zajedno.", new Location(45.2559, 19.8413)), CreatedAt.AddMinutes(1));
        PublishedOpenNowForTwoClubs.AddChallenge(new SocialChallengeContent("Predah pod Kosmajem", OpenNowStart, TimeSpan.FromHours(3), 2, 50, 20, "Predahnuli ste.", new Location(45.2559, 19.8413)), CreatedAt.AddMinutes(2));
        PublishedOpenNowForTwoClubs.AddChallenge(new SocialChallengeContent("Vrh Kosmaja", OpenNowStart, TimeSpan.FromHours(3), 2, 50, 20, "Osvojili ste vrh.", new Location(45.2559, 19.8413)), CreatedAt.AddMinutes(3));
        PublishedOpenNowForTwoClubs.Publish(PublishedOpenNowForTwoClubs.LastChangedAt);

        var createdInNovember = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
        RetiredWithChallengeSolvedInNovember = new("Vrhovi Vršca", "Povučeno osvajanje čiji je prvi izazov rešen u novembru.", PeakConquestDifficulty.Easy, createdInNovember);
        RetiredWithChallengeSolvedInNovember.AddChallenge(new SocialChallengeContent("Polazak iz Vršca", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 55, "Krenuli ste zajedno.", new Location(45.1200, 21.3000)), createdInNovember.AddMinutes(1));
        RetiredWithChallengeSolvedInNovember.AddChallenge(new SocialChallengeContent("Predah kod kule", new TimeOnly(11, 0), TimeSpan.FromHours(1), 2, 100, 20, "Predahnuli ste.", new Location(45.1250, 21.3200)), createdInNovember.AddMinutes(2));
        RetiredWithChallengeSolvedInNovember.AddChallenge(new SocialChallengeContent("Gudurički vrh", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(45.1300, 21.3900)), createdInNovember.AddMinutes(3));
        RetiredWithChallengeSolvedInNovember.Publish(RetiredWithChallengeSolvedInNovember.LastChangedAt);
        RetiredWithChallengeSolvedInNovember.Retire();

        // The four below need two participants, as many as the sailors' club of module Social has. PeakConquestRegistrationSeed
        // completes the three easy ones for the sailors.
        PublishedCompletedBySailors = new("Vrhovi Vlasine", "Objavljeno osvajanje koje je klub završio.", PeakConquestDifficulty.Easy, CreatedAt);
        PublishedCompletedBySailors.AddChallenge(new SocialChallengeContent("Polazak sa brane", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(42.7400, 22.3300)), CreatedAt.AddMinutes(1));
        PublishedCompletedBySailors.AddChallenge(new SocialChallengeContent("Predah iznad jezera", new TimeOnly(11, 0), TimeSpan.FromHours(1), 2, 100, 20, "Predahnuli ste.", new Location(42.7300, 22.3500)), CreatedAt.AddMinutes(2));
        PublishedCompletedBySailors.AddChallenge(new SocialChallengeContent("Veliki Čemernik", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(42.7200, 22.2800)), CreatedAt.AddMinutes(3));
        PublishedCompletedBySailors.Publish(PublishedCompletedBySailors.LastChangedAt);

        RetiredCompletedBySailorsAndPhotographers = new("Vrhovi Bukulje", "Povučeno osvajanje koje su završila dva kluba.", PeakConquestDifficulty.Easy, CreatedAt);
        RetiredCompletedBySailorsAndPhotographers.AddChallenge(new SocialChallengeContent("Polazak iz Aranđelovca", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(44.3100, 20.5600)), CreatedAt.AddMinutes(1));
        RetiredCompletedBySailorsAndPhotographers.AddChallenge(new SocialChallengeContent("Predah kod pećine", new TimeOnly(11, 0), TimeSpan.FromHours(1), 2, 100, 20, "Predahnuli ste.", new Location(44.3000, 20.5400)), CreatedAt.AddMinutes(2));
        RetiredCompletedBySailorsAndPhotographers.AddChallenge(new SocialChallengeContent("Vrh Bukulje", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(44.2900, 20.5200)), CreatedAt.AddMinutes(3));
        RetiredCompletedBySailorsAndPhotographers.Publish(RetiredCompletedBySailorsAndPhotographers.LastChangedAt);
        RetiredCompletedBySailorsAndPhotographers.Retire();

        // Only retired here. An archived conquest cannot be solved any more, so PeakConquestRegistrationSeed archives it after
        // the sailors have completed it.
        ArchivedCompletedBySailors = new("Vrhovi Cera", "Arhivirano osvajanje koje je klub ranije završio.", PeakConquestDifficulty.Easy, CreatedAt);
        ArchivedCompletedBySailors.AddChallenge(new SocialChallengeContent("Polazak iz Tekeriša", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(44.5600, 19.5200)), CreatedAt.AddMinutes(1));
        ArchivedCompletedBySailors.AddChallenge(new SocialChallengeContent("Predah kod spomenika na Ceru", new TimeOnly(11, 0), TimeSpan.FromHours(1), 2, 100, 20, "Predahnuli ste.", new Location(44.5800, 19.5000)), CreatedAt.AddMinutes(2));
        ArchivedCompletedBySailors.AddChallenge(new SocialChallengeContent("Vrh Cera", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(44.6000, 19.4800)), CreatedAt.AddMinutes(3));
        ArchivedCompletedBySailors.Publish(ArchivedCompletedBySailors.LastChangedAt);
        ArchivedCompletedBySailors.Retire();

        PublishedMediumForTeamOfTwo = new("Vrhovi Besne kobile", "Teže osvajanje za klubove sa bedževima i malom ekipom.", PeakConquestDifficulty.Medium, CreatedAt);
        PublishedMediumForTeamOfTwo.AddChallenge(new SocialChallengeContent("Polazak iz Vranja", new TimeOnly(9, 0), TimeSpan.FromHours(1), 2, 100, 20, "Krenuli ste zajedno.", new Location(42.5500, 21.9000)), CreatedAt.AddMinutes(1));
        PublishedMediumForTeamOfTwo.AddChallenge(new SocialChallengeContent("Predah na prevoju", new TimeOnly(11, 0), TimeSpan.FromHours(1), 2, 100, 20, "Predahnuli ste.", new Location(42.5400, 22.1000)), CreatedAt.AddMinutes(2));
        PublishedMediumForTeamOfTwo.AddChallenge(new SocialChallengeContent("Vrh Besne kobile", new TimeOnly(13, 0), TimeSpan.FromHours(1), 2, 100, 20, "Osvojili ste vrh.", new Location(42.5300, 22.2300)), CreatedAt.AddMinutes(3));
        PublishedMediumForTeamOfTwo.Publish(PublishedMediumForTeamOfTwo.LastChangedAt);
    }

    public static PeakConquest[] All =>
    [
        DraftWithoutChallenges, DraftReorderedWithOneMissingLocation, CompleteDraft, DraftWithTwoChallengesWithoutLocation, Published, PublishedMedium, Retired,
        PublishedForTeamOfThree, PublishedWithRegisteredPhotographers, RetiredWithRegisteredPhotographers, ArchivedWithRegisteredPhotographers,
        PublishedWithWithdrawnPhotographers, PublishedOpenNow, PublishedOpenNowForTwoClubs, RetiredWithChallengeSolvedInNovember,
        PublishedCompletedBySailors, RetiredCompletedBySailorsAndPhotographers, ArchivedCompletedBySailors, PublishedMediumForTeamOfTwo
    ];
}
