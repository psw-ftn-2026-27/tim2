using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.TreasureHunts;

namespace Games.Tests.Integration.Seeds;

internal static class TreasureHuntSeed
{
    public static readonly TreasureHunt DraftOldTownWithThreeLocationChallenges = new(
        "Blago Starog grada",
        "Pratite tragove kroz Stari grad, od Trga slobode do Dunavske ulice.",
        150,
        new HuntQuiz(
            "Trg slobode",
            "Stanite na Trg slobode i odgovorite na pitanja.",
            new QuizQuestions([
                new Question("Čiji spomenik stoji na trgu?", [new AnswerOption("Svetozara Miletića", true), new AnswerOption("Jovana Jovanovića Zmaja", false)]),
                new Question("Koja zgrada je preko puta katedrale?", [new AnswerOption("Gradska kuća", true), new AnswerOption("Pozorište", false)])
            ]),
            new QuizLocation(new Location(45.2551, 19.8451), 50)),
        [
            new HuntLocationChallenge(
                "Portal u Zmaj Jovinoj",
                new HiddenPointLayout(new Location(45.2554, 19.8466), [new HiddenPoint("/uploads/potraga-portal.jpg", new Location(45.2563, 19.8466))])),
            new HuntLocationChallenge(
                "Dvorište u Dunavskoj",
                new HiddenPointLayout(new Location(45.2549, 19.8490), [
                    new HiddenPoint("/uploads/potraga-dvoriste.jpg", new Location(45.2558, 19.8490)),
                    new HiddenPoint("/uploads/potraga-bunar.jpg", new Location(45.2549, 19.8503))
                ])),
            new HuntLocationChallenge(
                "Klupa u Dunavskom parku",
                new HiddenPointLayout(new Location(45.2546, 19.8510), [new HiddenPoint("/uploads/potraga-klupa.jpg", new Location(45.2537, 19.8510))]))
        ]);

    public static readonly TreasureHunt PublishedFortress;
    public static readonly TreasureHunt RetiredQuay;
    public static readonly TreasureHunt ArchivedLimanPark;
    // Its quiz is centered on ThirdExplorer's position, while Explorer stands far outside its range.
    public static readonly TreasureHunt PublishedSynagogueTrail;
    // The hidden point of its last location challenge lies on Explorer's position.
    public static readonly TreasureHunt PublishedNorthTrail;
    // Its first location challenge starts on SecondExplorer's position in Belgrade.
    public static readonly TreasureHunt PublishedKalemegdanTrail;
    public static readonly TreasureHunt RetiredCityPark;

    static TreasureHuntSeed()
    {
        PublishedFortress = new(
            "Tajne Petrovaradina",
            "Istražite tvrđavu od Sahat kule do podzemnih hodnika.",
            200,
            new HuntQuiz(
                "Sahat kula",
                "Stanite ispod Sahat kule i odgovorite na pitanje.",
                new QuizQuestions([
                    new Question("Šta je neobično na satu kule?", [new AnswerOption("Kazaljke su zamenjene", true), new AnswerOption("Nema brojeva", false)])
                ]),
                new QuizLocation(new Location(45.2522, 19.8622), 60)),
            [
                new HuntLocationChallenge(
                    "Gornja tvrđava",
                    new HiddenPointLayout(new Location(45.2530, 19.8640), [new HiddenPoint("/uploads/potraga-top.jpg", new Location(45.2539, 19.8640))])),
                new HuntLocationChallenge(
                    "Ulaz u hodnike",
                    new HiddenPointLayout(new Location(45.2515, 19.8650), [new HiddenPoint("/uploads/potraga-hodnik.jpg", new Location(45.2506, 19.8650))]))
            ]);
        PublishedFortress.Publish();

        RetiredQuay = new(
            "Šetnja kejom",
            "Prošetajte kejom od Varadinskog mosta do Štranda.",
            90,
            new HuntQuiz(
                "Varadinski most",
                "Stanite kod mosta i odgovorite na pitanje.",
                new QuizQuestions([
                    new Question("Koje godine je otvoren današnji most?", [new AnswerOption("2000", true), new AnswerOption("1961", false)])
                ]),
                new QuizLocation(new Location(45.2550, 19.8600), 40)),
            [
                new HuntLocationChallenge(
                    "Klupe na keju",
                    new HiddenPointLayout(new Location(45.2500, 19.8550), [new HiddenPoint("/uploads/potraga-kej.jpg", new Location(45.2509, 19.8550))])),
                new HuntLocationChallenge(
                    "Ulaz na Štrand",
                    new HiddenPointLayout(new Location(45.2440, 19.8480), [new HiddenPoint("/uploads/potraga-strand.jpg", new Location(45.2431, 19.8480))]))
            ]);
        RetiredQuay.Publish();
        RetiredQuay.Retire();

        ArchivedLimanPark = new(
            "Limanski park",
            "Pronađite skrivena mesta u Limanskom parku.",
            60,
            new HuntQuiz(
                "Ulaz u park",
                "Stanite na ulaz u park i odgovorite na pitanje.",
                new QuizQuestions([
                    new Question("Šta je u sredini parka?", [new AnswerOption("Jezero", true), new AnswerOption("Fontana", false)])
                ]),
                new QuizLocation(new Location(45.2400, 19.8400), 30)),
            [
                new HuntLocationChallenge(
                    "Jezero",
                    new HiddenPointLayout(new Location(45.2410, 19.8410), [new HiddenPoint("/uploads/potraga-jezero.jpg", new Location(45.2419, 19.8410))])),
                new HuntLocationChallenge(
                    "Igralište",
                    new HiddenPointLayout(new Location(45.2390, 19.8420), [new HiddenPoint("/uploads/potraga-igraliste.jpg", new Location(45.2381, 19.8420))]))
            ]);
        ArchivedLimanPark.Publish();
        ArchivedLimanPark.Retire();
        ArchivedLimanPark.Archive();

        PublishedSynagogueTrail = new(
            "Tragom sinagoge",
            "Od sinagoge do Zmaj Jovine, kroz dvorišta centra grada.",
            120,
            new HuntQuiz(
                "Ispred sinagoge",
                "Stanite ispred sinagoge i odgovorite na pitanja.",
                new QuizQuestions([
                    new Question("Koje godine je završena sinagoga?", [new AnswerOption("1909", true), new AnswerOption("1859", false)]),
                    new Question("Šta se danas održava u sinagogi?", [new AnswerOption("Koncerti", true), new AnswerOption("Sajmovi", false)])
                ]),
                new QuizLocation(new Location(45.2559, 19.8413), 50)),
            [
                new HuntLocationChallenge(
                    "Dvorište sinagoge",
                    new HiddenPointLayout(new Location(45.2565, 19.8420), [new HiddenPoint("/uploads/potraga-sinagoga-dvoriste.jpg", new Location(45.2574, 19.8420))])),
                new HuntLocationChallenge(
                    "Ulaz u Zmaj Jovinu",
                    new HiddenPointLayout(new Location(45.2556, 19.8440), [new HiddenPoint("/uploads/potraga-zmaj-jovina.jpg", new Location(45.2556, 19.8453))]))
            ]);
        PublishedSynagogueTrail.Publish();

        PublishedNorthTrail = new(
            "Severni krug",
            "Kroz parkove severnog dela grada, do klupe kod škole.",
            180,
            new HuntQuiz(
                "Ulaz u park",
                "Stanite na ulaz u park i odgovorite na pitanje.",
                new QuizQuestions([
                    new Question("Koje drvo raste kod ulaza?", [new AnswerOption("Lipa", true), new AnswerOption("Bor", false)])
                ]),
                new QuizLocation(new Location(45.2700, 19.8335), 30)),
            [
                new HuntLocationChallenge(
                    "Česma u parku",
                    new HiddenPointLayout(new Location(45.2690, 19.8335), [new HiddenPoint("/uploads/potraga-cesma.jpg", new Location(45.2699, 19.8335))])),
                new HuntLocationChallenge(
                    "Klupa kod škole",
                    new HiddenPointLayout(new Location(45.2662, 19.8335), [new HiddenPoint("/uploads/potraga-skola.jpg", new Location(45.2671, 19.8335))]))
            ]);
        PublishedNorthTrail.Publish();

        PublishedKalemegdanTrail = new(
            "Tajne Kalemegdana",
            "Od Pobednika do Rimskog bunara, kroz Beogradsku tvrđavu.",
            160,
            new HuntQuiz(
                "Kalemegdanski park",
                "Stanite na ulaz u park i odgovorite na pitanje.",
                new QuizQuestions([
                    new Question("Ko je izvajao Pobednika?", [new AnswerOption("Ivan Meštrović", true), new AnswerOption("Đorđe Jovanović", false)])
                ]),
                new QuizLocation(new Location(44.8230, 20.4500), 50)),
            [
                new HuntLocationChallenge(
                    "Pobednik",
                    new HiddenPointLayout(new Location(44.8176, 20.4569), [new HiddenPoint("/uploads/potraga-pobednik.jpg", new Location(44.8185, 20.4569))])),
                new HuntLocationChallenge(
                    "Rimski bunar",
                    new HiddenPointLayout(new Location(44.8200, 20.4520), [new HiddenPoint("/uploads/potraga-bunar-kalemegdan.jpg", new Location(44.8209, 20.4520))]))
            ]);
        PublishedKalemegdanTrail.Publish();

        RetiredCityPark = new(
            "Gradski park",
            "Skrivena mesta Futoškog parka.",
            70,
            new HuntQuiz(
                "Ulaz u Futoški park",
                "Stanite na ulaz u park i odgovorite na pitanje.",
                new QuizQuestions([
                    new Question("Koliko je star park?", [new AnswerOption("Više od sto godina", true), new AnswerOption("Pedeset godina", false)])
                ]),
                new QuizLocation(new Location(45.2480, 19.8220), 50)),
            [
                new HuntLocationChallenge(
                    "Stari hrast",
                    new HiddenPointLayout(new Location(45.2470, 19.8230), [new HiddenPoint("/uploads/potraga-hrast.jpg", new Location(45.2479, 19.8230))])),
                new HuntLocationChallenge(
                    "Bolnička kapija",
                    new HiddenPointLayout(new Location(45.2460, 19.8210), [new HiddenPoint("/uploads/potraga-kapija.jpg", new Location(45.2451, 19.8210))]))
            ]);
        RetiredCityPark.Publish();
        RetiredCityPark.Retire();
    }

    public static TreasureHunt[] All =>
    [
        DraftOldTownWithThreeLocationChallenges, PublishedFortress, RetiredQuay, ArchivedLimanPark,
        PublishedSynagogueTrail, PublishedNorthTrail, PublishedKalemegdanTrail, RetiredCityPark
    ];
}
