using Exploration.Domain.Locations;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class SurveyAnswerSeed
{
    public static readonly SurveyAnswer ExplorersEasyWalkingFortressAnswer = new(SurveySeed.PublishedTransportPreferences.Id, WellKnownUsers.Explorer,
        new AnswerChoices([TourDifficulty.Easy], ["tvrđava"], new Location(45.2517, 19.8659), TransportMode.Walking));
    public static readonly SurveyAnswer SecondExplorersHardRiverAnswer = new(SurveySeed.PublishedTransportPreferences.Id, WellKnownUsers.SecondExplorer,
        new AnswerChoices([TourDifficulty.Hard], ["dunav", "plaža"], new Location(45.2397, 19.8513), null));
    public static readonly SurveyAnswer FourthExplorersModerateWalkingNearFortressAnswer = new(SurveySeed.PublishedTransportPreferences.Id, WellKnownUsers.FourthExplorer,
        new AnswerChoices([TourDifficulty.Moderate], ["tvrđava", "muzej"], new Location(45.2600, 19.8700), TransportMode.Walking));

    public static readonly SurveyAnswer SecondExplorersModerateTourLengthAnswer = new(SurveySeed.ClosedTourLength.Id, WellKnownUsers.SecondExplorer,
        new AnswerChoices([TourDifficulty.Moderate], ["istorija"], new Location(45.2551, 19.8451), TransportMode.Bicycle));

    public static readonly SurveyAnswer SecondExplorersEasyFortressWishAnswer = new(SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour.Id, WellKnownUsers.SecondExplorer,
        new AnswerChoices([TourDifficulty.Easy, TourDifficulty.Moderate], ["tvrđava", "istorija"], new Location(45.2517, 19.8659), TransportMode.Walking));
    public static readonly SurveyAnswer ThirdExplorersModerateFortressWishAnswer = new(SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour.Id, WellKnownUsers.ThirdExplorer,
        new AnswerChoices([TourDifficulty.Moderate], ["tvrđava", "muzej"], new Location(45.2600, 19.8700), null));
    public static readonly SurveyAnswer FourthExplorersEasyFortressWishAnswer = new(SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour.Id, WellKnownUsers.FourthExplorer,
        new AnswerChoices([TourDifficulty.Easy], ["istorija", "dunav"], new Location(45.2530, 19.8640), TransportMode.Bicycle));
    public static readonly SurveyAnswer FifthExplorersHardFortressWishAnswer = new(SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour.Id, WellKnownUsers.FifthExplorer,
        new AnswerChoices([TourDifficulty.Hard], ["tvrđava"], new Location(45.2397, 19.8513), null));
    public static readonly SurveyAnswer SixthExplorersModerateFortressWishAnswer = new(SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour.Id, WellKnownUsers.SixthExplorer,
        new AnswerChoices([TourDifficulty.Moderate, TourDifficulty.Easy], ["muzej", "istorija"], new Location(45.2510, 19.8670), TransportMode.Walking));

    public static readonly SurveyAnswer SecondExplorersEasyMountainWishAnswer = new(SurveySeed.PublishedMountainWishesWithFourAnswers.Id, WellKnownUsers.SecondExplorer,
        new AnswerChoices([TourDifficulty.Easy], ["šuma"], new Location(45.1500, 19.7100), TransportMode.Walking));
    public static readonly SurveyAnswer ThirdExplorersModerateMountainWishAnswer = new(SurveySeed.PublishedMountainWishesWithFourAnswers.Id, WellKnownUsers.ThirdExplorer,
        new AnswerChoices([TourDifficulty.Moderate], ["manastir"], new Location(45.1478, 19.8017), null));
    public static readonly SurveyAnswer FourthExplorersHardMountainWishAnswer = new(SurveySeed.PublishedMountainWishesWithFourAnswers.Id, WellKnownUsers.FourthExplorer,
        new AnswerChoices([TourDifficulty.Hard], ["šuma", "vidikovac"], new Location(45.1520, 19.7150), TransportMode.Bicycle));
    public static readonly SurveyAnswer FifthExplorersModerateMountainWishAnswer = new(SurveySeed.PublishedMountainWishesWithFourAnswers.Id, WellKnownUsers.FifthExplorer,
        new AnswerChoices([TourDifficulty.Moderate], ["jezero"], new Location(45.1394, 19.8935), null));

    public static SurveyAnswer[] All => [ExplorersEasyWalkingFortressAnswer, SecondExplorersHardRiverAnswer, FourthExplorersModerateWalkingNearFortressAnswer, SecondExplorersModerateTourLengthAnswer,
        SecondExplorersEasyFortressWishAnswer, ThirdExplorersModerateFortressWishAnswer, FourthExplorersEasyFortressWishAnswer, FifthExplorersHardFortressWishAnswer, SixthExplorersModerateFortressWishAnswer,
        SecondExplorersEasyMountainWishAnswer, ThirdExplorersModerateMountainWishAnswer, FourthExplorersHardMountainWishAnswer, FifthExplorersModerateMountainWishAnswer];
}
