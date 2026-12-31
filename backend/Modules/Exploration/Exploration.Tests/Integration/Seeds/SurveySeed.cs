using Exploration.Domain.Surveys;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class SurveySeed
{
    public static readonly Survey DraftNextTourWishes = new(WellKnownUsers.Explorer, "Želje za sledeću turu", "Koje mesto u Novom Sadu biste voleli da obiđete sa vodičem?");
    public static readonly Survey PublishedTransportPreferences;
    public static readonly Survey ClosedTourLength;
    public static readonly Survey ClosedFortressWishesWithFiveAnswersAndATour;
    public static readonly Survey PublishedMountainWishesWithFourAnswers;
    public static readonly Survey SecondExplorersPublishedCityParks;
    public static readonly Survey SecondExplorersDraftFoodTour = new(WellKnownUsers.SecondExplorer, "Gastro tura", "Da li biste išli na turu po lokalnim pekarama i kafanama?");

    static SurveySeed()
    {
        PublishedTransportPreferences = new(WellKnownUsers.Explorer, "Prevoz na turi", "Da li više volite ture pešice, biciklom ili kolima?");
        PublishedTransportPreferences.Publish();

        ClosedTourLength = new(WellKnownUsers.Explorer, "Dužina ture", "Koliko sati bi trebalo da traje jedna tura?");
        ClosedTourLength.Publish();
        ClosedTourLength.Close();

        ClosedFortressWishesWithFiveAnswersAndATour = new(WellKnownUsers.Explorer, "Želje za turu oko tvrđave", "Kakvu turu oko Petrovaradinske tvrđave biste voleli?");
        ClosedFortressWishesWithFiveAnswersAndATour.Publish();
        ClosedFortressWishesWithFiveAnswersAndATour.Close();

        PublishedMountainWishesWithFourAnswers = new(WellKnownUsers.Explorer, "Želje za planinsku turu", "Kakvu turu po Fruškoj gori biste voleli?");
        PublishedMountainWishesWithFourAnswers.Publish();

        SecondExplorersPublishedCityParks = new(WellKnownUsers.SecondExplorer, "Gradski parkovi", "Koji park u Novom Sadu biste voleli da obiđete sa vodičem?");
        SecondExplorersPublishedCityParks.Publish();
    }

    public static Survey[] All => [DraftNextTourWishes, PublishedTransportPreferences, ClosedTourLength, ClosedFortressWishesWithFiveAnswersAndATour, PublishedMountainWishesWithFourAnswers, SecondExplorersPublishedCityParks, SecondExplorersDraftFoodTour];
}
