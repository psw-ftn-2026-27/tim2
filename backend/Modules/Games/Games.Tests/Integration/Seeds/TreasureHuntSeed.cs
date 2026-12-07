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
    }

    public static TreasureHunt[] All => [DraftOldTownWithThreeLocationChallenges, PublishedFortress, RetiredQuay, ArchivedLimanPark];
}
