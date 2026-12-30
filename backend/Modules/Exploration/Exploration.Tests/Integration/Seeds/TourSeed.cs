using Exploration.Domain.Locations;
using Exploration.Domain.SearchZones;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourSeed
{
    public static readonly Tour FortressWalk = new(WellKnownUsers.Explorer, "Šetnja tvrđavom", "Šetnja počinje na Gornjem platou Petrovaradinske tvrđave, vodi pored Sahat kule i podzemnih vojnih galerija, a završava se pogledom na Dunav.", TourDifficulty.Easy, ["istorija", "priroda"]);
    public static readonly Tour CityStroll = new(WellKnownUsers.Explorer, "Šetnja centrom", "Kratak opis gradske šetnje.", TourDifficulty.Moderate, ["grad"]);
    public static readonly Tour SecondExplorersTrail = new(WellKnownUsers.SecondExplorer, "Tuđa staza", "Kratak opis staze drugog autora.", TourDifficulty.Easy, ["grad"]);
    public static readonly Tour DraftFortressHistoryFromSurvey = new(WellKnownUsers.Explorer, "Istorija tvrđave", "Kratak opis ture nastale iz upitnika.", TourDifficulty.Easy, ["tvrđava", "istorija"], SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour.Id);
    public static readonly Tour DraftNoviSadCentreFromZone = new(WellKnownUsers.Explorer, "Centar Novog Sada", "Kratak opis ture nastale iz zone.", TourDifficulty.Easy, ["grad"], sourceZone: new SearchZone(new Location(45.2551, 19.8452)));
    public static readonly Tour PublishableRiverside;
    public static readonly Tour PublishableFortressGalleriesFromAnsweredSurvey;
    public static readonly Tour PublishedVineyards;
    public static readonly Tour PublishedMonasteries;
    public static readonly Tour PublishedLakeside;
    public static readonly Tour PublishedFreeParkWalk;
    public static readonly Tour PublishedCheapGallery;
    public static readonly Tour PublishedModeratelyPricedFortress;
    public static readonly Tour PublishedExpensiveMountain;
    public static readonly Tour ArchivedCastle;
    public static readonly Tour DraftOldTownWithThreeKeyPoints;
    public static readonly Tour SecondExplorersDraftMarketWithTwoKeyPoints;
    public static readonly Tour PublishedBridgesWithTwoKeyPoints;
    public static readonly Tour PublishedKalemegdanWithVisibleKeyPointInBelgrade;
    public static readonly Tour PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade;
    public static readonly Tour PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade;
    public static readonly Tour DraftDorcolWithVisibleKeyPointInBelgrade;
    public static readonly Tour ArchivedTasmajdanWithVisibleKeyPointInBelgrade;
    public static readonly Tour PublishedSynagogueWithSecretOnVisibleKeyPoint;
    public static readonly Tour ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition;
    public static readonly Tour ArchivedZrenjaninWithMixedSessions;
    public static readonly Tour ArchivedSuboticaWithOnlyActiveSessions;
    public static readonly Tour ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint;
    public static readonly Tour SecondExplorersPublishedValjevoFortressFromItsZone;
    public static readonly Tour SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches;
    public static readonly Tour PublishedSabacFortressFromAHighlightedZone;
    public static readonly Tour FirstPublishedSmederevoFortressFromItsZone;
    public static readonly Tour SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone;
    public static readonly Tour PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt;
    public static readonly Tour DraftNisFortressFromItsZoneWithAKeyPointInIt;

    static TourSeed()
    {
        PublishableRiverside = new(WellKnownUsers.Explorer, "Staza uz Dunav", "Staza kreće od Ribarskog ostrva, prati obalu Dunava pored gradske plaže Štrand i završava se kod Mosta slobode, uz više mesta za predah.", TourDifficulty.Easy, ["priroda"]);
        PublishableRiverside.ChangeRecommendedGroupSize(2, 10);
        PublishableRiverside.AddTransportTime(TransportMode.Walking, 90);
        PublishableRiverside.ChangePrice(1500);
        PublishableRiverside.AddKeyPoint("Ribarsko ostrvo", "Polazna tačka kod ulaza na Ribarsko ostrvo.", "/images/ribarsko-ostrvo.jpg", new Location(45.2381, 19.8742), null, true);
        PublishableRiverside.AddKeyPoint("Štrand", "Gradska plaža na obali Dunava.", "/images/strand.jpg", new Location(45.2440, 19.8530), null, true);
        PublishableRiverside.AddKeyPoint("Most slobode", "Završetak staze kod viseće konstrukcije mosta.", "/images/most-slobode-kraj.jpg", new Location(45.2390, 19.8290), "Ispod mosta je mirno mesto za predah.", false);
        PublishableRiverside.SetCalculatedLength(5.6);

        PublishableFortressGalleriesFromAnsweredSurvey = new(WellKnownUsers.Explorer, "Galerije Petrovaradina", "Obilazak počinje kod Sahat kule na Petrovaradinskoj tvrđavi, vodi pored ateljea i galerija u starim kasarnama i završava se u Podgrađu.", TourDifficulty.Easy, ["tvrđava"], SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour.Id);
        PublishableFortressGalleriesFromAnsweredSurvey.ChangeRecommendedGroupSize(2, 10);
        PublishableFortressGalleriesFromAnsweredSurvey.AddTransportTime(TransportMode.Walking, 60);
        PublishableFortressGalleriesFromAnsweredSurvey.AddKeyPoint("Sahat kula", "Kula sa velikim satom iznad Dunava.", "/images/sahat-kula.jpg", new Location(45.2530, 19.8620), null, true);
        PublishableFortressGalleriesFromAnsweredSurvey.AddKeyPoint("Podgrađe", "Stare ulice ispod tvrđave.", "/images/podgradje.jpg", new Location(45.2540, 19.8650), null, true);
        PublishableFortressGalleriesFromAnsweredSurvey.SetCalculatedLength(0.9);

        PublishedVineyards = new(WellKnownUsers.Explorer, "Vinogradi Sremskih Karlovaca", "Tura vodi kroz vinograde na obroncima Fruške gore, uz obilazak dva porodična podruma i degustaciju bermeta u Sremskim Karlovcima.", TourDifficulty.Moderate, ["vino", "priroda"]);
        PublishedVineyards.ChangeRecommendedGroupSize(4, 12);
        PublishedVineyards.AddTransportTime(TransportMode.Bicycle, 60);
        PublishedVineyards.AddKeyPoint("Trg Branka Radičevića", "Centralni trg Sremskih Karlovaca sa česmom Četiri lava.", "/images/karlovci-trg.jpg", new Location(45.2027, 19.9342), null, true);
        PublishedVineyards.AddKeyPoint("Porodični podrum", "Vinski podrum sa degustacijom bermeta.", "/images/bermet-podrum.jpg", new Location(45.1986, 19.9301), "Najstarija buradi su u zadnjem delu podruma.", false);
        PublishedVineyards.SetCalculatedLength(4.2);
        PublishedVineyards.Publish();

        PublishedMonasteries = new(WellKnownUsers.Explorer, "Fruškogorski manastiri", "Tura obilazi tri fruškogorska manastira: Krušedol, Grgeteg i Novo Hopovo, sa pauzom za ručak u podnožju nacionalnog parka.", TourDifficulty.Hard, ["istorija"]);
        PublishedMonasteries.ChangeRecommendedGroupSize(1, 8);
        PublishedMonasteries.AddTransportTime(TransportMode.Car, 45);
        PublishedMonasteries.AddKeyPoint("Manastir Krušedol", "Zadužbina porodice Branković.", "/images/krusedol.jpg", new Location(45.1185, 19.9473), null, true);
        PublishedMonasteries.AddKeyPoint("Manastir Grgeteg", "Manastir na južnim padinama Fruške gore.", "/images/grgeteg.jpg", new Location(45.1394, 19.8935), null, true);
        PublishedMonasteries.AddKeyPoint("Manastir Novo Hopovo", "Manastir sa crkvom iz šesnaestog veka.", "/images/novo-hopovo.jpg", new Location(45.1478, 19.8017), "U porti raste stara lipa.", false);
        PublishedMonasteries.SetCalculatedLength(21.3);
        PublishedMonasteries.Publish();

        PublishedLakeside = new(WellKnownUsers.SecondExplorer, "Staza oko Palićkog jezera", "Staza obilazi Palićko jezero od Velike terase do Ženskog štranda, pored Vodotornja i Muzičkog paviljona, uz odmor u parku kraj obale.", TourDifficulty.Easy, ["priroda", "jezero"]);
        PublishedLakeside.ChangeRecommendedGroupSize(2, 20);
        PublishedLakeside.AddTransportTime(TransportMode.Walking, 120);
        PublishedLakeside.AddTransportTime(TransportMode.Bicycle, 45);
        PublishedLakeside.AddKeyPoint("Velika terasa", "Polazna tačka na obali jezera.", "/images/velika-terasa.jpg", new Location(46.1005, 19.7633), null, true);
        PublishedLakeside.AddKeyPoint("Ženski štrand", "Plaža na severnoj obali jezera.", "/images/zenski-strand.jpg", new Location(46.1037, 19.7676), null, true);
        PublishedLakeside.SetCalculatedLength(3.1);
        PublishedLakeside.Publish();

        PublishedFreeParkWalk = new(WellKnownUsers.SecondExplorer, "Šetnja Dunavskim parkom", "Šetnja vodi kroz Dunavski park, od jezerceta sa ostrvom i labudovima, pored spomenika Đuri Jakšiću, do izlaza ka Zmaj Jovinoj ulici.", TourDifficulty.Easy, ["park"]);
        PublishedFreeParkWalk.ChangeRecommendedGroupSize(1, 15);
        PublishedFreeParkWalk.AddTransportTime(TransportMode.Walking, 40);
        PublishedFreeParkWalk.ChangePrice(0);
        PublishedFreeParkWalk.AddKeyPoint("Jezerce sa ostrvom", "Jezerce sa labudovima u sredini parka.", "/images/jezerce.jpg", new Location(45.2533, 19.8506), null, true);
        PublishedFreeParkWalk.AddKeyPoint("Spomenik Đuri Jakšiću", "Spomenik pesniku u severnom delu parka.", "/images/djura-jaksic.jpg", new Location(45.2545, 19.8491), null, true);
        PublishedFreeParkWalk.SetCalculatedLength(0.6);
        PublishedFreeParkWalk.Publish();

        PublishedCheapGallery = new(WellKnownUsers.SecondExplorer, "Obilazak galerija", "Obilazak počinje u Galeriji Matice srpske, nastavlja se kroz Spomen-zbirku Pavla Beljanskog i završava u Galeriji likovne umetnosti poklon-zbirci Rajka Mamuzića.", TourDifficulty.Easy, ["umetnost"]);
        PublishedCheapGallery.ChangeRecommendedGroupSize(1, 10);
        PublishedCheapGallery.AddTransportTime(TransportMode.Walking, 75);
        PublishedCheapGallery.ChangePrice(500);
        PublishedCheapGallery.AddKeyPoint("Galerija Matice srpske", "Zbirka srpske umetnosti od osamnaestog veka.", "/images/galerija-matice.jpg", new Location(45.2558, 19.8496), null, true);
        PublishedCheapGallery.AddKeyPoint("Spomen-zbirka Pavla Beljanskog", "Zbirka srpske umetnosti dvadesetog veka.", "/images/beljanski.jpg", new Location(45.2563, 19.8487), null, true);
        PublishedCheapGallery.SetCalculatedLength(0.4);
        PublishedCheapGallery.Publish();

        PublishedModeratelyPricedFortress = new(WellKnownUsers.SecondExplorer, "Podzemlje tvrđave", "Obilazak vodi kroz podzemne vojne galerije Petrovaradinske tvrđave, sa vodičem i fenjerima, uz priču o odbrani tvrđave i njenim graditeljima.", TourDifficulty.Moderate, ["grad"]);
        PublishedModeratelyPricedFortress.ChangeRecommendedGroupSize(2, 8);
        PublishedModeratelyPricedFortress.AddTransportTime(TransportMode.Car, 30);
        PublishedModeratelyPricedFortress.ChangePrice(1200);
        PublishedModeratelyPricedFortress.AddKeyPoint("Ulaz u galerije", "Mesto gde vodič deli fenjere.", "/images/ulaz-galerije.jpg", new Location(45.2508, 19.8649), null, true);
        PublishedModeratelyPricedFortress.AddKeyPoint("Podzemni hodnik", "Najduži hodnik ispod tvrđave.", "/images/podzemni-hodnik.jpg", new Location(45.2515, 19.8630), "U hodniku se čuje odjek koraka sa svih nivoa.", false);
        PublishedModeratelyPricedFortress.SetCalculatedLength(1.2);
        PublishedModeratelyPricedFortress.Publish();

        PublishedExpensiveMountain = new(WellKnownUsers.SecondExplorer, "Uspon na Crveni čot", "Celodnevni uspon na Crveni čot, najviši vrh Fruške gore, kreće iz Iriškog venca, prolazi pored TV tornja i vraća se šumskim putem do polazne tačke.", TourDifficulty.Hard, ["planina"]);
        PublishedExpensiveMountain.ChangeRecommendedGroupSize(2, 6);
        PublishedExpensiveMountain.AddTransportTime(TransportMode.Car, 50);
        PublishedExpensiveMountain.ChangePrice(3000);
        PublishedExpensiveMountain.AddKeyPoint("Iriški venac", "Polazna tačka kod spomenika.", "/images/iriski-venac.jpg", new Location(45.1497, 19.8603), null, true);
        PublishedExpensiveMountain.AddKeyPoint("Crveni čot", "Najviši vrh Fruške gore.", "/images/crveni-cot.jpg", new Location(45.1564, 19.7186), "Sa vrha se po vedrom danu vidi Avala.", false);
        PublishedExpensiveMountain.SetCalculatedLength(14.8);
        PublishedExpensiveMountain.Publish();

        ArchivedCastle = new(WellKnownUsers.Explorer, "Dvorac Fantast", "Obilazak dvorca Fantast kod Bečeja vodi kroz kapelu, park i konjušnicu, uz priču o porodici Dunđerski i njihovoj ergeli, sa šetnjom do obližnjeg jezera.", TourDifficulty.Easy, ["istorija"]);
        ArchivedCastle.ChangeRecommendedGroupSize(2, 15);
        ArchivedCastle.AddTransportTime(TransportMode.Car, 40);
        ArchivedCastle.AddKeyPoint("Kapela", "Kapela uz dvorac Fantast.", "/images/fantast-kapela.jpg", new Location(45.6247, 20.0617), null, true);
        ArchivedCastle.AddKeyPoint("Konjušnica", "Konjušnica nekadašnje ergele Dunđerskih.", "/images/fantast-konjusnica.jpg", new Location(45.6232, 20.0638), null, true);
        ArchivedCastle.SetCalculatedLength(0.8);
        ArchivedCastle.Publish();
        ArchivedCastle.Archive();

        DraftOldTownWithThreeKeyPoints = new(WellKnownUsers.Explorer, "Stari grad Sombora", "Kratak opis šetnje kroz stari grad.", TourDifficulty.Easy, ["grad"]);
        DraftOldTownWithThreeKeyPoints.AddKeyPoint("Gradska kuća", "Zgrada gradske kuće na glavnom trgu.", "/images/gradska-kuca.jpg", new Location(45.7733, 19.1151), null, true);
        DraftOldTownWithThreeKeyPoints.AddKeyPoint("Županija", "Zgrada Županije sa najvećom slikom u zemlji.", "/images/zupanija.jpg", new Location(45.7745, 19.1123), "Slika Bitka kod Sente zauzima ceo zid sale.", false);
        DraftOldTownWithThreeKeyPoints.AddKeyPoint("Karmelićanski samostan", "Samostan u mirnom delu centra.", "/images/samostan.jpg", new Location(45.7722, 19.1170), "Ispod samostana postoje stare podrumske prostorije.", false);

        SecondExplorersDraftMarketWithTwoKeyPoints = new(WellKnownUsers.SecondExplorer, "Pijaca i okolina", "Kratak opis obilaska pijace.", TourDifficulty.Easy, ["grad"]);
        SecondExplorersDraftMarketWithTwoKeyPoints.AddKeyPoint("Ulaz u pijacu", "Glavni ulaz sa tezgama voća.", "/images/pijaca-ulaz.jpg", new Location(45.2551, 19.8451), null, true);
        SecondExplorersDraftMarketWithTwoKeyPoints.AddKeyPoint("Riblja pijaca", "Deo pijace sa ribom sa Dunava.", "/images/riblja-pijaca.jpg", new Location(45.2559, 19.8462), "Najbolja riba stiže pre sedam ujutru.", false);

        PublishedBridgesWithTwoKeyPoints = new(WellKnownUsers.Explorer, "Mostovi Novog Sada", "Obilazak vodi duž keja od Varadinskog mosta do Mosta slobode, uz priču o tome kako su mostovi rušeni i ponovo građeni tokom istorije grada.", TourDifficulty.Hard, ["most"]);
        PublishedBridgesWithTwoKeyPoints.ChangeRecommendedGroupSize(1, 10);
        PublishedBridgesWithTwoKeyPoints.AddTransportTime(TransportMode.Car, 35);
        PublishedBridgesWithTwoKeyPoints.AddKeyPoint("Varadinski most", "Most koji spaja centar sa Petrovaradinom.", "/images/varadinski-most.jpg", new Location(45.2526, 19.8650), null, true);
        PublishedBridgesWithTwoKeyPoints.AddKeyPoint("Most slobode", "Viseći most na izlazu iz grada.", "/images/most-slobode.jpg", new Location(45.2390, 19.8290), "Most je obnovljen 2005. godine.", false);
        PublishedBridgesWithTwoKeyPoints.SetCalculatedLength(3.2);
        PublishedBridgesWithTwoKeyPoints.Publish();

        PublishedKalemegdanWithVisibleKeyPointInBelgrade = new(WellKnownUsers.SecondExplorer, "Kalemegdanska tvrđava", "Obilazak počinje kod spomenika Pobedniku na Kalemegdanu, vodi kroz Gornji i Donji grad i završava se na ušću Save u Dunav.", TourDifficulty.Easy, ["beograd"]);
        PublishedKalemegdanWithVisibleKeyPointInBelgrade.ChangeRecommendedGroupSize(1, 10);
        PublishedKalemegdanWithVisibleKeyPointInBelgrade.AddTransportTime(TransportMode.Walking, 60);
        PublishedKalemegdanWithVisibleKeyPointInBelgrade.ChangePrice(500);
        PublishedKalemegdanWithVisibleKeyPointInBelgrade.AddKeyPoint("Pobednik", "Spomenik Pobedniku iznad ušća.", "/images/pobednik.jpg", new Location(44.8231, 20.4504), null, true);
        PublishedKalemegdanWithVisibleKeyPointInBelgrade.AddKeyPoint("Ušće", "Mesto gde se Sava uliva u Dunav.", "/images/usce.jpg", new Location(44.8250, 20.4460), "Sa kule Nebojša vidi se cela reka.", false);
        PublishedKalemegdanWithVisibleKeyPointInBelgrade.SetCalculatedLength(1.4);
        PublishedKalemegdanWithVisibleKeyPointInBelgrade.Publish();

        PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade = new(WellKnownUsers.SecondExplorer, "Skadarlija i Zemun", "Obilazak počinje u boemskoj Skadarliji, a nastavlja se preko reke do Gardoša i starog zemunskog keja, uz priču o dva grada koja su postala jedan.", TourDifficulty.Moderate, ["beograd"]);
        PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.ChangeRecommendedGroupSize(2, 12);
        PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.AddTransportTime(TransportMode.Bicycle, 90);
        PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.ChangePrice(800);
        PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.AddKeyPoint("Skadarlija", "Kaldrmisana ulica boema.", "/images/skadarlija.jpg", new Location(44.8150, 20.4600), "Najstarija kafana ima tajni podrum.", false);
        PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.AddKeyPoint("Gardoš", "Kula na zemunskom brdu.", "/images/gardos.jpg", new Location(44.8433, 20.4011), null, true);
        PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.SetCalculatedLength(7.9);
        PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Publish();

        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade = new(WellKnownUsers.Explorer, "Od Trga republike do Avale", "Tura počinje na Trgu republike, penje se do Avalskog tornja i vraća se u grad do Slavije, uz priču o tome kako je grad rastao ka jugu.", TourDifficulty.Hard, ["beograd"]);
        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.ChangeRecommendedGroupSize(2, 8);
        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.AddTransportTime(TransportMode.Car, 120);
        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.ChangePrice(2000);
        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.AddKeyPoint("Trg republike", "Glavni gradski trg.", "/images/trg-republike.jpg", new Location(44.8176, 20.4600), "Ispod trga je stari bunker.", false);
        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.AddKeyPoint("Avalski toranj", "Toranj na vrhu Avale.", "/images/avalski-toranj.jpg", new Location(44.6953, 20.5160), null, true);
        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.AddKeyPoint("Slavija", "Najveći kružni tok u gradu.", "/images/slavija.jpg", new Location(44.8027, 20.4663), null, true);
        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.SetCalculatedLength(29.6);
        PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Publish();

        DraftDorcolWithVisibleKeyPointInBelgrade = new(WellKnownUsers.Explorer, "Dorćol", "Kratak opis šetnje Dorćolom.", TourDifficulty.Easy, ["beograd"]);
        DraftDorcolWithVisibleKeyPointInBelgrade.AddKeyPoint("Bajrakli džamija", "Jedina sačuvana džamija u gradu.", "/images/bajrakli.jpg", new Location(44.8250, 20.4620), null, true);

        ArchivedTasmajdanWithVisibleKeyPointInBelgrade = new(WellKnownUsers.Explorer, "Tašmajdanski park", "Šetnja vodi kroz Tašmajdanski park, pored crkve Svetog Marka i starih rimskih kamenoloma, do zgrade Narodne skupštine na rubu parka.", TourDifficulty.Easy, ["beograd"]);
        ArchivedTasmajdanWithVisibleKeyPointInBelgrade.ChangeRecommendedGroupSize(1, 15);
        ArchivedTasmajdanWithVisibleKeyPointInBelgrade.AddTransportTime(TransportMode.Walking, 45);
        ArchivedTasmajdanWithVisibleKeyPointInBelgrade.AddKeyPoint("Crkva Svetog Marka", "Crkva na ivici parka.", "/images/sveti-marko.jpg", new Location(44.8090, 20.4730), null, true);
        ArchivedTasmajdanWithVisibleKeyPointInBelgrade.AddKeyPoint("Narodna skupština", "Zgrada skupštine na rubu parka.", "/images/skupstina.jpg", new Location(44.8117, 20.4655), "Kamenolomi ispod parka potiču iz rimskog doba.", false);
        ArchivedTasmajdanWithVisibleKeyPointInBelgrade.SetCalculatedLength(1.1);
        ArchivedTasmajdanWithVisibleKeyPointInBelgrade.Publish();
        ArchivedTasmajdanWithVisibleKeyPointInBelgrade.Archive();

        PublishedSynagogueWithSecretOnVisibleKeyPoint = new(WellKnownUsers.SecondExplorer, "Sinagoga i Jevrejska ulica", "Obilazak počinje ispred Novosadske sinagoge, nastavlja se Jevrejskom ulicom pored starih trgovačkih kuća i završava se na Trgu mladenaca.", TourDifficulty.Easy, ["grad"]);
        PublishedSynagogueWithSecretOnVisibleKeyPoint.ChangeRecommendedGroupSize(1, 12);
        PublishedSynagogueWithSecretOnVisibleKeyPoint.AddTransportTime(TransportMode.Walking, 50);
        PublishedSynagogueWithSecretOnVisibleKeyPoint.ChangePrice(700);
        PublishedSynagogueWithSecretOnVisibleKeyPoint.AddKeyPoint("Novosadska sinagoga", "Sinagoga sa velikom kupolom u Jevrejskoj ulici.", "/images/sinagoga.jpg", new Location(45.2532, 19.8414), "Orgulje u sinagogi se i danas koriste za koncerte.", true);
        PublishedSynagogueWithSecretOnVisibleKeyPoint.AddKeyPoint("Trg mladenaca", "Mali trg na kraju Jevrejske ulice.", "/images/trg-mladenaca.jpg", new Location(45.2514, 19.8385), "Na trgu je nekada bila gradska vaga.", false);
        PublishedSynagogueWithSecretOnVisibleKeyPoint.SetCalculatedLength(0.5);
        PublishedSynagogueWithSecretOnVisibleKeyPoint.Publish();

        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition = new(WellKnownUsers.Explorer, "Knez Mihailova ulica", "Šetnja počinje kod spomenika knezu Mihailu na Trgu republike, vodi Knez Mihailovom ulicom pored starih palata i završava se na ulazu u Kalemegdanski park.", TourDifficulty.Easy, ["beograd"]);
        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.ChangeRecommendedGroupSize(1, 10);
        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.AddTransportTime(TransportMode.Walking, 40);
        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.AddKeyPoint("Spomenik knezu Mihailu", "Konjanička statua na Trgu republike.", "/images/knez-mihailo.jpg", new Location(44.8164, 20.4600), "Vajar je statuu izlio u Firenci.", true);
        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.AddKeyPoint("Knez Mihailova ulica", "Pešačka ulica sa palatama iz devetnaestog veka.", "/images/knez-mihailova.jpg", new Location(44.8176, 20.4569), "Ispod ulice su ostaci rimskog Singidunuma.", false);
        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.AddKeyPoint("Ulaz u Kalemegdan", "Ulaz u park na kraju ulice.", "/images/kalemegdan-ulaz.jpg", new Location(44.8215, 20.4515), "Kod ulaza je nekada bio gradski šanac.", false);
        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.SetCalculatedLength(1.0);
        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.Publish();
        ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.Archive();

        ArchivedZrenjaninWithMixedSessions = new(WellKnownUsers.Explorer, "Centar Zrenjanina", "Šetnja počinje na Trgu slobode ispred Gradske kuće, prelazi Mali most preko starog toka Begeja i završava se kod Narodnog pozorišta Toša Jovanović.", TourDifficulty.Easy, ["grad"]);
        ArchivedZrenjaninWithMixedSessions.ChangeRecommendedGroupSize(1, 10);
        ArchivedZrenjaninWithMixedSessions.AddTransportTime(TransportMode.Walking, 45);
        ArchivedZrenjaninWithMixedSessions.AddKeyPoint("Gradska kuća Zrenjanina", "Zgrada sa satom na Trgu slobode.", "/images/zrenjanin-gradska-kuca.jpg", new Location(45.3816, 20.3906), null, true);
        ArchivedZrenjaninWithMixedSessions.AddKeyPoint("Mali most", "Pešački most preko starog toka Begeja.", "/images/mali-most.jpg", new Location(45.3797, 20.3885), "Most je premeštan dva puta.", false);
        ArchivedZrenjaninWithMixedSessions.AddKeyPoint("Narodno pozorište", "Najstarija pozorišna zgrada u gradu.", "/images/zrenjanin-pozoriste.jpg", new Location(45.3809, 20.3866), null, true);
        ArchivedZrenjaninWithMixedSessions.SetCalculatedLength(0.7);
        ArchivedZrenjaninWithMixedSessions.Publish();
        ArchivedZrenjaninWithMixedSessions.Archive();

        ArchivedSuboticaWithOnlyActiveSessions = new(WellKnownUsers.Explorer, "Secesija Subotice", "Obilazak vodi od Gradske kuće, najpoznatijeg secesijskog zdanja u gradu, do Rajhlove palate sa šarenom fasadom i Muzeja savremene umetnosti.", TourDifficulty.Easy, ["umetnost"]);
        ArchivedSuboticaWithOnlyActiveSessions.ChangeRecommendedGroupSize(1, 12);
        ArchivedSuboticaWithOnlyActiveSessions.AddTransportTime(TransportMode.Walking, 30);
        ArchivedSuboticaWithOnlyActiveSessions.AddKeyPoint("Gradska kuća Subotice", "Secesijska zgrada sa visokim tornjem.", "/images/subotica-gradska-kuca.jpg", new Location(46.1003, 19.6656), null, true);
        ArchivedSuboticaWithOnlyActiveSessions.AddKeyPoint("Rajhlova palata", "Palata sa fasadom od majolike.", "/images/rajhlova-palata.jpg", new Location(46.0989, 19.6614), "Arhitekta je palatu gradio za sebe.", false);
        ArchivedSuboticaWithOnlyActiveSessions.SetCalculatedLength(0.5);
        ArchivedSuboticaWithOnlyActiveSessions.Publish();
        ArchivedSuboticaWithOnlyActiveSessions.Archive();

        ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint = new(WellKnownUsers.Explorer, "Vršačka kula", "Tura počinje u centru Vršca kod Vladičanskog dvora, penje se kroz vinograde do Vršačke kule na brdu i nudi pogled na celu ravnicu.", TourDifficulty.Moderate, ["istorija", "priroda"]);
        ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.ChangeRecommendedGroupSize(2, 10);
        ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.AddTransportTime(TransportMode.Walking, 90);
        ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.AddKeyPoint("Vladičanski dvor", "Dvor u centru Vršca.", "/images/vladicanski-dvor.jpg", new Location(45.1206, 21.3003), null, true);
        ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.AddKeyPoint("Vršačka kula", "Srednjovekovna kula na brdu iznad grada.", "/images/vrsacka-kula.jpg", new Location(45.1203, 21.3195), "Sa kule se vide tri države.", false);
        ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.SetCalculatedLength(2.4);
        ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.Publish();
        ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.Archive();

        SecondExplorersPublishedValjevoFortressFromItsZone = new(WellKnownUsers.SecondExplorer, "Valjevska Tešnjar čaršija", "Šetnja počinje u staroj Tešnjar čaršiji uz obalu Kolubare, prolazi pored zanatskih radnji iz devetnaestog veka i završava se na brdu Kličevac.", TourDifficulty.Easy, ["istorija"], sourceZone: new SearchZone(new Location(44.2751, 19.8982)));
        SecondExplorersPublishedValjevoFortressFromItsZone.ChangeRecommendedGroupSize(1, 10);
        SecondExplorersPublishedValjevoFortressFromItsZone.AddTransportTime(TransportMode.Walking, 60);
        SecondExplorersPublishedValjevoFortressFromItsZone.AddKeyPoint("Tešnjar", "Stara čaršija uz Kolubaru.", "/images/tesnjar.jpg", new Location(44.2751, 19.8982), null, true);
        SecondExplorersPublishedValjevoFortressFromItsZone.AddKeyPoint("Kličevac", "Brdo sa pogledom na grad.", "/images/klicevac.jpg", new Location(44.2900, 19.9200), null, true);
        SecondExplorersPublishedValjevoFortressFromItsZone.SetCalculatedLength(2.4);
        SecondExplorersPublishedValjevoFortressFromItsZone.Publish();

        SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches = new(WellKnownUsers.SecondExplorer, "Valjevski Pećina park", "Obilazak vodi kroz park Pećina na južnom kraju Valjeva, pored izvora i starog mlina, i završava se kod spomenika Desanki Maksimović.", TourDifficulty.Easy, ["priroda"], sourceZone: new SearchZone(new Location(44.2600, 19.8982)));
        SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches.ChangeRecommendedGroupSize(1, 10);
        SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches.AddTransportTime(TransportMode.Walking, 40);
        SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches.AddKeyPoint("Pećina", "Park sa izvorom.", "/images/pecina.jpg", new Location(44.2600, 19.8982), null, true);
        SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches.AddKeyPoint("Spomenik Desanki", "Spomenik pesnikinji.", "/images/desanka.jpg", new Location(44.2700, 19.8900), null, true);
        SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches.SetCalculatedLength(1.3);
        SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches.Publish();

        PublishedSabacFortressFromAHighlightedZone = new(WellKnownUsers.Explorer, "Šabačka tvrđava", "Tura počinje u centru Šapca kod crkve Svetih apostola, vodi Masarikovom ulicom do keja na Savi i završava se kod ostataka Šabačke tvrđave.", TourDifficulty.Easy, ["istorija"], sourceZone: new SearchZone(new Location(44.7553, 19.6923)));
        PublishedSabacFortressFromAHighlightedZone.ChangeRecommendedGroupSize(1, 10);
        PublishedSabacFortressFromAHighlightedZone.AddTransportTime(TransportMode.Walking, 50);
        PublishedSabacFortressFromAHighlightedZone.AddKeyPoint("Crkva Svetih apostola", "Crkva u centru grada.", "/images/sabac-crkva.jpg", new Location(44.7553, 19.6923), null, true);
        PublishedSabacFortressFromAHighlightedZone.AddKeyPoint("Šabačka tvrđava", "Ostaci tvrđave na Savi.", "/images/sabac-tvrdjava.jpg", new Location(44.7700, 19.7100), null, true);
        PublishedSabacFortressFromAHighlightedZone.SetCalculatedLength(2.1);
        PublishedSabacFortressFromAHighlightedZone.Publish();

        FirstPublishedSmederevoFortressFromItsZone = new(WellKnownUsers.Explorer, "Smederevska tvrđava", "Obilazak počinje na glavnom trgu Smedereva, vodi do zidina Smederevske tvrđave na ušću Jezave u Dunav i obuhvata Mali grad i Veliki grad.", TourDifficulty.Easy, ["istorija"], sourceZone: new SearchZone(new Location(44.6653, 20.9300)));
        FirstPublishedSmederevoFortressFromItsZone.ChangeRecommendedGroupSize(1, 10);
        FirstPublishedSmederevoFortressFromItsZone.AddTransportTime(TransportMode.Walking, 70);
        FirstPublishedSmederevoFortressFromItsZone.AddKeyPoint("Trg Smedereva", "Glavni gradski trg.", "/images/smederevo-trg.jpg", new Location(44.6653, 20.9300), null, true);
        FirstPublishedSmederevoFortressFromItsZone.AddKeyPoint("Mali grad", "Unutrašnje utvrđenje tvrđave.", "/images/mali-grad.jpg", new Location(44.6700, 20.9500), null, true);
        FirstPublishedSmederevoFortressFromItsZone.SetCalculatedLength(1.8);
        FirstPublishedSmederevoFortressFromItsZone.Publish();

        SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone = new(WellKnownUsers.SecondExplorer, "Smederevski kej", "Šetnja vodi od glavnog trga Smedereva do keja na Dunavu, pored starih vila i pristaništa, i završava se kod Zlatnog breza na ivici grada.", TourDifficulty.Easy, ["priroda"], sourceZone: new SearchZone(new Location(44.6653, 20.9300)));
        SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone.ChangeRecommendedGroupSize(1, 10);
        SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone.AddTransportTime(TransportMode.Walking, 45);
        SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone.AddKeyPoint("Kej", "Šetalište uz Dunav.", "/images/smederevo-kej.jpg", new Location(44.6655, 20.9302), null, true);
        SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone.AddKeyPoint("Zlatni brez", "Kraj šetališta.", "/images/zlatni-brez.jpg", new Location(44.6800, 20.9600), null, true);
        SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone.SetCalculatedLength(2.6);
        SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone.Publish();

        PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt = new(WellKnownUsers.Explorer, "Kraljevo i Žiča", "Tura počinje na severu Kraljeva kod Narodnog muzeja, a nastavlja se do manastira Žiče, krunidbene crkve srpskih kraljeva, i vraća se u grad.", TourDifficulty.Moderate, ["istorija"], sourceZone: new SearchZone(new Location(43.7258, 20.6896)));
        PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt.ChangeRecommendedGroupSize(1, 10);
        PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt.AddTransportTime(TransportMode.Car, 30);
        PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt.AddKeyPoint("Narodni muzej", "Muzej na severu grada.", "/images/kraljevo-muzej.jpg", new Location(43.7400, 20.7100), null, true);
        PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt.AddKeyPoint("Žiča", "Krunidbeni manastir.", "/images/zica.jpg", new Location(43.7500, 20.7200), null, true);
        PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt.SetCalculatedLength(9.5);
        PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt.Publish();
        DraftNisFortressFromItsZoneWithAKeyPointInIt = new(WellKnownUsers.SecondExplorer, "Niška tvrđava", "Kratak opis ture nastale iz zone koja još nije objavljena.", TourDifficulty.Easy, ["istorija"], sourceZone: new SearchZone(new Location(43.3247, 21.8958)));
        DraftNisFortressFromItsZoneWithAKeyPointInIt.AddKeyPoint("Stambol kapija", "Ulaz u tvrđavu.", "/images/stambol-kapija.jpg", new Location(43.3247, 21.8958), null, true);
    }

    public static Tour[] All => [FortressWalk, CityStroll, SecondExplorersTrail, DraftFortressHistoryFromSurvey, DraftNoviSadCentreFromZone, PublishableRiverside, PublishableFortressGalleriesFromAnsweredSurvey, PublishedVineyards, PublishedMonasteries, PublishedLakeside, PublishedFreeParkWalk, PublishedCheapGallery, PublishedModeratelyPricedFortress, PublishedExpensiveMountain, ArchivedCastle, DraftOldTownWithThreeKeyPoints, SecondExplorersDraftMarketWithTwoKeyPoints, PublishedBridgesWithTwoKeyPoints, PublishedKalemegdanWithVisibleKeyPointInBelgrade, PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade, PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade, DraftDorcolWithVisibleKeyPointInBelgrade, ArchivedTasmajdanWithVisibleKeyPointInBelgrade, PublishedSynagogueWithSecretOnVisibleKeyPoint, ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition, ArchivedZrenjaninWithMixedSessions, ArchivedSuboticaWithOnlyActiveSessions, ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint, SecondExplorersPublishedValjevoFortressFromItsZone, SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches, PublishedSabacFortressFromAHighlightedZone, FirstPublishedSmederevoFortressFromItsZone, SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone, PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt, DraftNisFortressFromItsZoneWithAKeyPointInIt];
}
