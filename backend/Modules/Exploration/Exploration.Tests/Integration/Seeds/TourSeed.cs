using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.Tours;
using Games.Tests.Integration.Seeds;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourSeed
{
    public static readonly Tour FortressWalk = new(WellKnownUsers.Explorer, "Šetnja tvrđavom", "Šetnja počinje na Gornjem platou Petrovaradinske tvrđave, vodi pored Sahat kule i podzemnih vojnih galerija, a završava se pogledom na Dunav.", TourDifficulty.Easy, ["istorija", "priroda"], new RecommendedGroupSize(1, 10));
    public static readonly Tour CityStroll = new(WellKnownUsers.Explorer, "Šetnja centrom", "Kratak opis gradske šetnje.", TourDifficulty.Moderate, ["grad"], new RecommendedGroupSize(1, 10));
    public static readonly Tour SecondExplorersTrail = new(WellKnownUsers.SecondExplorer, "Tuđa staza", "Kratak opis staze drugog autora.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
    public static readonly Tour PublishableRiverside;
    public static readonly Tour PublishableQuayWithExistingProduct;
    public static readonly Tour PublishedVineyards;
    public static readonly Tour PublishedMonasteries;
    public static readonly Tour PublishedVineyardsByBicycleEasy;
    public static readonly Tour PublishedWineAndHeritageWalk;
    public static readonly Tour PublishedFortressWithHiddenFirstKeyPoint;
    public static readonly Tour PublishedLakes;
    public static readonly Tour ArchivedOldTownWalk;
    public static readonly Tour DraftWithKeyPoints;
    public static readonly Tour DraftWithFullyDetailedKeyPoint;
    public static readonly Tour DraftWithAlternatives;
    public static readonly Tour PublishableLimanWithUnchosenStory;
    // A story changes only while its tour is a draft, so the stories of a published tour are built
    // here, before the tour is published. KeyPointNarrationSeed lists them with the other stories.
    public static readonly KeyPointNarration VineyardsStartStoryWithActiveTrimmedTake;
    public static readonly KeyPointNarration VineyardsCellarStoryWithActiveGeneratedTake;
    public static readonly Tour PublishedSuboticaWithDetails;
    public static readonly Tour DraftNearLocationChallenge;
    public static readonly Tour DraftWithBoundLocationChallenge;
    public static readonly Tour PublishableWithRetiredQuiz;
    public static readonly Tour PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz;
    public static readonly Tour PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge;
    public static readonly Tour PublishedCityChallengesWithTwoBoundKeyPoints;
    public static readonly Tour PublishedZrenjaninWithClosedSecondaryKeyPoint;
    public static readonly Tour PublishedZrenjaninWithClosedEssentialKeyPoint;
    public static readonly Tour PublishedZrenjaninWithOneOpenKeyPoint;
    public static readonly Tour PublishedKarlovciWithAlternative;

    static TourSeed()
    {
        DraftWithKeyPoints = new(WellKnownUsers.Explorer, "Od stanice do tvrđave", "Kratak opis ture sa ključnim tačkama.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        DraftWithKeyPoints.AddKeyPoint(new KeyPoint("Železnička stanica", "Polazna tačka ture.", "/images/seed-stanica.jpg", null, new Location(45.2655, 19.8293), true), 0);
        DraftWithKeyPoints.AddKeyPoint(new KeyPoint("Trg slobode", "Srce grada.", "/images/seed-trg.jpg", "Ispod spomenika je stara kapsula.", new Location(45.2551, 19.8452), false), 1.9);

        DraftWithFullyDetailedKeyPoint = new(WellKnownUsers.Explorer, "Detalji Trga slobode", "Kratak opis ture sa obeleženim detaljima.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        DraftWithFullyDetailedKeyPoint.AddKeyPoint(new KeyPoint("Trg slobode", "Srce grada.", "/images/seed-detalji-trg.jpg", null, new Location(45.2551, 19.8452), true), 0);
        DraftWithFullyDetailedKeyPoint.AddKeyPointDetail(DraftWithFullyDetailedKeyPoint.KeyPoints[0].Id, "Spomenik Miletiću", "Spomenik je delo Ivana Meštrovića.", new DetailFrame(10, 10, 20, 30));
        DraftWithFullyDetailedKeyPoint.AddKeyPointDetail(DraftWithFullyDetailedKeyPoint.KeyPoints[0].Id, "Katedrala", "Toranj je visok 72 metra.", new DetailFrame(40, 5, 15, 50));
        DraftWithFullyDetailedKeyPoint.AddKeyPointDetail(DraftWithFullyDetailedKeyPoint.KeyPoints[0].Id, "Gradska kuća", "Zgrada je podignuta 1895. godine.", new DetailFrame(60, 20, 30, 40));
        DraftWithFullyDetailedKeyPoint.AddKeyPointDetail(DraftWithFullyDetailedKeyPoint.KeyPoints[0].Id, "Hotel Vojvodina", "Najstariji hotel u gradu.", new DetailFrame(0, 60, 25, 40));
        DraftWithFullyDetailedKeyPoint.AddKeyPointDetail(DraftWithFullyDetailedKeyPoint.KeyPoints[0].Id, "Palata Tanurdžić", "Palata je zatvarala trg sa juga.", new DetailFrame(70, 70, 30, 30));

        // The first key point has conditions and three alternatives, the first of them with conditions too; the second key point is secondary.
        DraftWithAlternatives = new(WellKnownUsers.Explorer, "Kroz sva godišnja doba", "Kratak opis ture sa alternativama.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        DraftWithAlternatives.AddKeyPoint(new KeyPoint("Štrand", "Gradska plaža.", "/images/seed-alternative-strand.jpg", null, new Location(45.2361, 19.8474), true), 0);
        DraftWithAlternatives.AddKeyPoint(new KeyPoint("Most slobode", "Kraj ture kod mosta.", "/images/seed-alternative-most.jpg", null, new Location(45.241, 19.859), true), 1.1);
        DraftWithAlternatives.ChangeAvailability(DraftWithAlternatives.KeyPoints[0].Id, new Availability([new Season(5, 15, 9, 15)], [new OpeningHours(DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(20, 30))], true));
        DraftWithAlternatives.AddAlternative(DraftWithAlternatives.KeyPoints[0].Id, "Limanski park", new Location(45.241, 19.846), "Park je nastao na mestu bare.");
        DraftWithAlternatives.AddAlternative(DraftWithAlternatives.KeyPoints[0].Id, "Univerzitetski kampus", new Location(45.246, 19.851), "Kampus je podignut na nasutom pesku.");
        DraftWithAlternatives.AddAlternative(DraftWithAlternatives.KeyPoints[0].Id, "Sunčani kej", new Location(45.2475, 19.8605), "Kej je obnovljen posle poplave.");
        DraftWithAlternatives.ChangeAlternativeAvailability(DraftWithAlternatives.KeyPoints[0].Id, DraftWithAlternatives.KeyPoints[0].Alternatives[0].Id, new Availability([new Season(11, 1, 3, 1)], [], false));
        DraftWithAlternatives.MarkAsSecondary(DraftWithAlternatives.KeyPoints[1].Id);

        PublishableLimanWithUnchosenStory = new(WellKnownUsers.Explorer, "Kroz Liman", "Šetnja kreće od Univerzitetskog kampusa, vodi kroz Limanski park pored jezerceta i završava se na keju kod Štranda, uz priču o tome kako je nastao novi deo grada.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        PublishableLimanWithUnchosenStory.AddTransportTime(TransportMode.Walking, 40);
        PublishableLimanWithUnchosenStory.AddKeyPoint(new KeyPoint("Kampus", "Početak šetnje kroz Liman.", "/images/seed-liman-1.jpg", null, new Location(45.246, 19.851), true), 0);
        PublishableLimanWithUnchosenStory.AddKeyPoint(new KeyPoint("Limanski park", "Kraj šetnje u parku.", "/images/seed-liman-2.jpg", null, new Location(45.241, 19.846), true), 0.8);

        PublishableRiverside = new(WellKnownUsers.Explorer, "Staza uz Dunav", "Staza kreće od Ribarskog ostrva, prati obalu Dunava pored gradske plaže Štrand i završava se kod Mosta slobode, uz više mesta za predah.", TourDifficulty.Easy, ["priroda"], new RecommendedGroupSize(1, 10));
        PublishableRiverside.AddTransportTime(TransportMode.Walking, 90);
        PublishableRiverside.AddKeyPoint(new KeyPoint("Ribarsko ostrvo", "Početak staze uz Dunav.", "/images/seed-publishableriverside-1.jpg", null, new Location(45.238, 19.877), true), 0);
        PublishableRiverside.AddKeyPoint(new KeyPoint("Most slobode", "Kraj staze kod mosta.", "/images/seed-publishableriverside-2.jpg", null, new Location(45.241, 19.859), true), 1.5);

        PublishableQuayWithExistingProduct = new(WellKnownUsers.Explorer, "Šetnja kejom", "Šetnja počinje kod Varadinskog mosta, prati Sunčani kej pored Dunavskog parka i završava se kod Kamenjara, uz pogled na Petrovaradinsku tvrđavu.", TourDifficulty.Easy, ["priroda", "grad"], new RecommendedGroupSize(1, 10));
        PublishableQuayWithExistingProduct.AddTransportTime(TransportMode.Walking, 50);
        PublishableQuayWithExistingProduct.AddKeyPoint(new KeyPoint("Varadinski most", "Početak šetnje kejom.", "/images/seed-publishablequay-1.jpg", null, new Location(45.251, 19.862), true), 0);
        PublishableQuayWithExistingProduct.AddKeyPoint(new KeyPoint("Kamenjar", "Kraj šetnje kejom.", "/images/seed-publishablequay-2.jpg", null, new Location(45.244, 19.873), true), 1.2);

        PublishedVineyards = new(WellKnownUsers.Explorer, "Vinogradi Sremskih Karlovaca", "Tura vodi kroz vinograde na obroncima Fruške gore, uz obilazak dva porodična podruma i degustaciju bermeta u Sremskim Karlovcima.", TourDifficulty.Moderate, ["vino", "priroda"], new RecommendedGroupSize(1, 10));
        PublishedVineyards.AddTransportTime(TransportMode.Bicycle, 60);
        PublishedVineyards.AddKeyPoint(new KeyPoint("Porodični podrum", "Prvi podrum na turi.", "/images/seed-publishedvineyards-1.jpg", "Podrum je star dva veka.", new Location(45.201, 19.935), true), 0);
        PublishedVineyards.AddKeyPoint(new KeyPoint("Degustacija bermeta", "Završetak u Sremskim Karlovcima.", "/images/seed-publishedvineyards-2.jpg", "Recept bermeta čuva jedna porodica.", new Location(45.203, 19.933), false), 0.3);
        PublishedVineyards.Publish(new TourPricing(TourPricingType.Paid, 30), []);

        PublishedMonasteries = new(WellKnownUsers.Explorer, "Fruškogorski manastiri", "Tura obilazi tri fruškogorska manastira: Krušedol, Grgeteg i Novo Hopovo, sa pauzom za ručak u podnožju nacionalnog parka.", TourDifficulty.Hard, ["istorija"], new RecommendedGroupSize(1, 10));
        PublishedMonasteries.AddTransportTime(TransportMode.Car, 45);
        PublishedMonasteries.AddKeyPoint(new KeyPoint("Krušedol", "Prvi manastir na turi.", "/images/seed-publishedmonasteries-1.jpg", "U porti je zakopana kapsula iz 1901. godine.", new Location(45.121, 19.944), true), 0);
        PublishedMonasteries.AddKeyPoint(new KeyPoint("Novo Hopovo", "Poslednji manastir na turi.", "/images/seed-publishedmonasteries-2.jpg", "Zvono sa kule se čuje do Iriga.", new Location(45.15, 19.864), true), 7.2);
        PublishedMonasteries.Publish(new TourPricing(TourPricingType.Free, null), []);

        PublishedVineyardsByBicycleEasy = new(WellKnownUsers.SecondExplorer, "Laka vožnja kroz vinograde", "Laka vožnja biciklom vodi ravnim putem kroz vinograde podno Fruške gore, uz kratko zadržavanje kod vidikovca i povratak istim putem do polazne tačke.", TourDifficulty.Easy, ["vino", "priroda"], new RecommendedGroupSize(1, 10));
        PublishedVineyardsByBicycleEasy.AddTransportTime(TransportMode.Bicycle, 40);
        PublishedVineyardsByBicycleEasy.AddKeyPoint(new KeyPoint("Polazna tačka", "Početak vožnje kroz vinograde.", "/images/seed-publishedvineyardsbybicycleeasy-1.jpg", "Prva loza je zasađena pre sto godina.", new Location(45.199, 19.93), true), 0);
        PublishedVineyardsByBicycleEasy.AddKeyPoint(new KeyPoint("Stari podrum", "Kratak predah kod starog podruma.", "/images/seed-publishedvineyardsbybicycleeasy-2.jpg", "Ključ podruma visi iza vrata.", new Location(45.195, 19.925), true), 0.7);
        PublishedVineyardsByBicycleEasy.AddKeyPoint(new KeyPoint("Vidikovac", "Kratko zadržavanje kod vidikovca.", "/images/seed-publishedvineyardsbybicycleeasy-3.jpg", "Sa vidikovca se po vedrom danu vidi Beograd.", new Location(45.19, 19.92), true), 1.3);
        // The last key point of the tour has no story.
        var editing = new NarrationEditing();
        var recorded = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        VineyardsStartStoryWithActiveTrimmedTake = editing.AddTake(PublishedVineyardsByBicycleEasy, PublishedVineyardsByBicycleEasy.KeyPoints[0].Id, WellKnownUsers.SecondExplorer, null,
            new NarrationTakeContent(NarrationSource.Recorded, new AudioClip("seed-vinogradi-1.webm", 80), new Transcript("Prvu lozu ovde je zasadio deda današnjeg vlasnika."), null), recorded);
        editing.TrimTake(PublishedVineyardsByBicycleEasy, WellKnownUsers.SecondExplorer, VineyardsStartStoryWithActiveTrimmedTake, VineyardsStartStoryWithActiveTrimmedTake.Takes[0].Id, new AudioTrim(5, 65));
        editing.ChooseActiveTake(PublishedVineyardsByBicycleEasy, WellKnownUsers.SecondExplorer, VineyardsStartStoryWithActiveTrimmedTake, VineyardsStartStoryWithActiveTrimmedTake.Takes[0].Id);
        VineyardsCellarStoryWithActiveGeneratedTake = editing.AddTake(PublishedVineyardsByBicycleEasy, PublishedVineyardsByBicycleEasy.KeyPoints[1].Id, WellKnownUsers.SecondExplorer, null,
            new NarrationTakeContent(NarrationSource.Generated, new AudioClip("seed-vinogradi-2.mp3", 45), new Transcript("Podrum je iskopan u lesu i leti i zimi ima istu temperaturu."), new VoiceSettings("sr-zenski", 1)), recorded);
        editing.ChooseActiveTake(PublishedVineyardsByBicycleEasy, WellKnownUsers.SecondExplorer, VineyardsCellarStoryWithActiveGeneratedTake, VineyardsCellarStoryWithActiveGeneratedTake.Takes[0].Id);
        new TourPublishing().Publish(PublishedVineyardsByBicycleEasy, [VineyardsStartStoryWithActiveTrimmedTake, VineyardsCellarStoryWithActiveGeneratedTake], new TourPricing(TourPricingType.Paid, 60), []);

        PublishedWineAndHeritageWalk = new(WellKnownUsers.SecondExplorer, "Vino i nasleđe Karlovaca", "Šetnja vodi od Saborne crkve i Patrijaršijskog dvora do Stražilova, uz obilazak starog podruma i priču o istoriji vinarstva u Sremskim Karlovcima.", TourDifficulty.Moderate, ["vino", "istorija"], new RecommendedGroupSize(1, 10));
        PublishedWineAndHeritageWalk.AddTransportTime(TransportMode.Walking, 120);
        PublishedWineAndHeritageWalk.AddKeyPoint(new KeyPoint("Saborna crkva", "Početak šetnje.", "/images/seed-publishedwineandheritagewalk-1.jpg", null, new Location(45.2025, 19.933), true), 0);
        PublishedWineAndHeritageWalk.AddKeyPoint(new KeyPoint("Stražilovo", "Kraj šetnje.", "/images/seed-publishedwineandheritagewalk-2.jpg", null, new Location(45.189, 19.915), true), 2.1);
        PublishedWineAndHeritageWalk.Publish(new TourPricing(TourPricingType.Free, null), []);

        PublishedFortressWithHiddenFirstKeyPoint = new(WellKnownUsers.SecondExplorer, "Tajne Petrovaradina", "Tura počinje u podzemnim galerijama Petrovaradinske tvrđave, čija se tačna lokacija otkriva tek posle kupovine, a završava se šetnjom kroz Dunavski park.", TourDifficulty.Moderate, ["istorija"], new RecommendedGroupSize(1, 10));
        PublishedFortressWithHiddenFirstKeyPoint.AddTransportTime(TransportMode.Walking, 60);
        PublishedFortressWithHiddenFirstKeyPoint.AddKeyPoint(new KeyPoint("Podzemne galerije", "Skriveni početak ture.", "/images/seed-publishedfortresswithhiddenfirstkeypoint-1.jpg", "Ulaz je iza treće kapije.", new Location(45.2523, 19.8616), false), 0);
        PublishedFortressWithHiddenFirstKeyPoint.AddKeyPoint(new KeyPoint("Dunavski park", "Kraj ture u parku.", "/images/seed-publishedfortresswithhiddenfirstkeypoint-2.jpg", null, new Location(45.2556, 19.8494), true), 1.0);
        PublishedFortressWithHiddenFirstKeyPoint.Publish(new TourPricing(TourPricingType.Paid, 40), []);

        PublishedLakes = new(WellKnownUsers.SecondExplorer, "Jezera Fruške gore", "Tura povezuje Ledinačko i Beočinsko jezero šumskim putem preko grebena Fruške gore, uz predah na proplanku i pogled na ravnicu sa druge strane Dunava.", TourDifficulty.Moderate, ["priroda"], new RecommendedGroupSize(1, 10));
        PublishedLakes.AddTransportTime(TransportMode.Walking, 180);
        PublishedLakes.AddKeyPoint(new KeyPoint("Ledinačko jezero", "Početak ture kraj jezera.", "/images/seed-publishedlakes-1.jpg", null, new Location(45.196, 19.792), true), 0);
        PublishedLakes.AddKeyPoint(new KeyPoint("Beočinsko jezero", "Kraj ture kraj jezera.", "/images/seed-publishedlakes-2.jpg", null, new Location(45.18, 19.73), true), 8.5);
        PublishedLakes.Publish(new TourPricing(TourPricingType.Paid, 70), []);

        ArchivedOldTownWalk = new(WellKnownUsers.Explorer, "Stari grad zimi", "Zimska šetnja vodi od Trga slobode kroz Dunavsku i Zmaj Jovinu ulicu do Katoličke porte, uz priču o starim zanatskim radnjama i gradskim kafanama.", TourDifficulty.Easy, ["grad", "istorija"], new RecommendedGroupSize(1, 10));
        ArchivedOldTownWalk.AddTransportTime(TransportMode.Walking, 75);
        ArchivedOldTownWalk.AddKeyPoint(new KeyPoint("Trg slobode", "Početak zimske šetnje.", "/images/seed-archivedoldtownwalk-1.jpg", null, new Location(45.2551, 19.8452), true), 0);
        ArchivedOldTownWalk.AddKeyPoint(new KeyPoint("Katolička porta", "Kraj zimske šetnje.", "/images/seed-archivedoldtownwalk-2.jpg", null, new Location(45.256, 19.844), true), 0.2);
        ArchivedOldTownWalk.Publish(new TourPricing(TourPricingType.Paid, 20), []);
        ArchivedOldTownWalk.Archive();

        // The first key points lie about 70 m from the start of the published location challenge in Games.
        DraftNearLocationChallenge = new(WellKnownUsers.Explorer, "Kroz Futoški park", "Kratak opis ture pored lokacijskog izazova.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        DraftNearLocationChallenge.AddKeyPoint(new KeyPoint("Futoški park", "Početak ture u parku.", "/images/seed-futoski-park.jpg", "Najstarije drvo u parku je platan.", new Location(45.2505, 19.8505), true), 0);
        DraftNearLocationChallenge.AddKeyPoint(new KeyPoint("Trg slobode", "Kraj ture na trgu.", "/images/seed-futoski-trg.jpg", null, new Location(45.2551, 19.8452), true), 0.7);

        DraftWithBoundLocationChallenge = new(WellKnownUsers.Explorer, "Izazovi Futoškog parka", "Kratak opis ture sa vezanim izazovom.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        DraftWithBoundLocationChallenge.AddKeyPoint(new KeyPoint("Ulaz u park", "Početak ture kod ulaza.", "/images/seed-izazovi-ulaz.jpg", "Kapija je iz 1910. godine.", new Location(45.2505, 19.8505), true), 0);
        DraftWithBoundLocationChallenge.AddKeyPoint(new KeyPoint("Jezerce", "Predah kod jezerceta.", "/images/seed-izazovi-jezerce.jpg", "U jezercetu žive kornjače.", new Location(45.2495, 19.8495), true), 0.1);
        DraftWithBoundLocationChallenge.AddKeyPoint(new KeyPoint("Trg slobode", "Kraj ture na trgu.", "/images/seed-izazovi-trg.jpg", null, new Location(45.2551, 19.8452), true), 0.8);
        DraftWithBoundLocationChallenge.AttachChallenge(DraftWithBoundLocationChallenge.KeyPoints[0].Id, new KeyPointChallenge(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id), true);

        // The quiz was active when it was bound and has been retired in Games since.
        PublishableWithRetiredQuiz = new(WellKnownUsers.Explorer, "Kviz starog grada", "Šetnja počinje na Trgu slobode uz kviz o starom gradu, vodi kroz Zmaj Jovinu i Dunavsku ulicu i završava se u Dunavskom parku pored jezerceta.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        PublishableWithRetiredQuiz.AddTransportTime(TransportMode.Walking, 40);
        PublishableWithRetiredQuiz.AddKeyPoint(new KeyPoint("Trg slobode", "Početak šetnje uz kviz.", "/images/seed-kviz-trg.jpg", "Ispod spomenika je stara kapsula.", new Location(45.2551, 19.8452), true), 0);
        PublishableWithRetiredQuiz.AddKeyPoint(new KeyPoint("Dunavski park", "Kraj šetnje u parku.", "/images/seed-kviz-park.jpg", null, new Location(45.2556, 19.8494), true), 0.4);
        PublishableWithRetiredQuiz.AttachChallenge(PublishableWithRetiredQuiz.KeyPoints[0].Id, new KeyPointChallenge(ChallengeKind.Quiz, QuizSeed.RetiredOldTownQuiz.Id), true);

        PublishedSuboticaWithDetails = new(WellKnownUsers.SecondExplorer, "Secesija Subotice", "Šetnja vodi od Gradske kuće do Rajhlove palate, uz traženje secesijskih detalja na fasadama: majolike, kovanih ograda i cvetnih motiva koje su graditelji ostavili pre više od sto godina.", TourDifficulty.Easy, ["istorija", "grad"], new RecommendedGroupSize(1, 10));
        PublishedSuboticaWithDetails.AddTransportTime(TransportMode.Walking, 45);
        PublishedSuboticaWithDetails.AddKeyPoint(new KeyPoint("Gradska kuća", "Početak šetnje.", "/images/seed-publishedsuboticawithdetails-1.jpg", "Sa tornja se vidi Palić.", new Location(46.1003, 19.6656), true), 0);
        PublishedSuboticaWithDetails.AddKeyPoint(new KeyPoint("Rajhlova palata", "Kraj šetnje.", "/images/seed-publishedsuboticawithdetails-2.jpg", null, new Location(46.0991, 19.6612), true), 0.4);
        PublishedSuboticaWithDetails.AddKeyPointDetail(PublishedSuboticaWithDetails.KeyPoints[0].Id, "Majolika na krovu", "Crep je doneo Žolnai iz Pečuja.", new DetailFrame(10, 5, 30, 20));
        PublishedSuboticaWithDetails.AddKeyPointDetail(PublishedSuboticaWithDetails.KeyPoints[0].Id, "Vitraž iznad ulaza", "Vitraž prikazuje mađarske vladare.", new DetailFrame(40, 50, 20, 30));
        PublishedSuboticaWithDetails.AddKeyPointDetail(PublishedSuboticaWithDetails.KeyPoints[1].Id, "Srce na fasadi", "Arhitekta je palatu gradio za svoj dom.", new DetailFrame(30, 20, 25, 25));
        PublishedSuboticaWithDetails.Publish(new TourPricing(TourPricingType.Free, null), []);

        // The quiz was active when the tour was published and has been retired in Games since.
        PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz = new(WellKnownUsers.SecondExplorer, "Priče starog grada", "Šetnja počinje na Trgu slobode, gde priču otključava kviz o starom gradu, i vodi kroz Zmaj Jovinu ulicu do Dunavskog parka i njegovog jezerceta.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.AddTransportTime(TransportMode.Walking, 40);
        PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.AddKeyPoint(new KeyPoint("Trg slobode", "Početak šetnje uz kviz.", "/images/seed-price-trg.jpg", "Ispod spomenika je stara kapsula.", new Location(45.2551, 19.8452), true), 0);
        PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.AddKeyPoint(new KeyPoint("Dunavski park", "Kraj šetnje u parku.", "/images/seed-price-park.jpg", null, new Location(45.2556, 19.8494), true), 0.4);
        PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.AttachChallenge(PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.KeyPoints[0].Id, new KeyPointChallenge(ChallengeKind.Quiz, QuizSeed.RetiredOldTownQuiz.Id), true);
        PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.Publish(new TourPricing(TourPricingType.Free, null), [new KeyPointChallenge(ChallengeKind.Quiz, QuizSeed.RetiredOldTownQuiz.Id)]);

        PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge = new(WellKnownUsers.SecondExplorer, "Tajne Futoškog parka", "Šetnja počinje kod ulaza u Futoški park, gde priču otključava lokacijski izazov skrivenih mesta, i završava se na Trgu slobode u centru grada.", TourDifficulty.Easy, ["grad", "priroda"], new RecommendedGroupSize(1, 10));
        PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.AddTransportTime(TransportMode.Walking, 30);
        PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.AddKeyPoint(new KeyPoint("Ulaz u Futoški park", "Početak šetnje uz izazov.", "/images/seed-tajne-ulaz.jpg", "Kapija parka je iz 1910. godine.", new Location(45.2505, 19.8505), true), 0);
        PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.AddKeyPoint(new KeyPoint("Trg slobode", "Kraj šetnje na trgu.", "/images/seed-tajne-trg.jpg", null, new Location(45.2551, 19.8452), true), 0.7);
        PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.AttachChallenge(PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.KeyPoints[0].Id, new KeyPointChallenge(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id), true);
        PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.Publish(new TourPricing(TourPricingType.Free, null), [new KeyPointChallenge(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id)]);

        // The first key point is bound to the quiz retired in Games since, the second to the active location challenge.
        PublishedCityChallengesWithTwoBoundKeyPoints = new(WellKnownUsers.SecondExplorer, "Gradski izazovi", "Šetnja povezuje Trg slobode i Futoški park, gde priče dveju tačaka otključavaju kviz i lokacijski izazov, i završava se u Dunavskom parku pored jezerceta.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        PublishedCityChallengesWithTwoBoundKeyPoints.AddTransportTime(TransportMode.Walking, 60);
        PublishedCityChallengesWithTwoBoundKeyPoints.AddKeyPoint(new KeyPoint("Trg slobode", "Početak šetnje uz kviz.", "/images/seed-izazovi-grad-trg.jpg", "Sat na Gradskoj kući kasni minut.", new Location(45.2551, 19.8452), true), 0);
        PublishedCityChallengesWithTwoBoundKeyPoints.AddKeyPoint(new KeyPoint("Futoški park", "Predah uz lokacijski izazov.", "/images/seed-izazovi-grad-park.jpg", "Najstarije drvo u parku je platan.", new Location(45.2505, 19.8505), true), 0.7);
        PublishedCityChallengesWithTwoBoundKeyPoints.AddKeyPoint(new KeyPoint("Dunavski park", "Kraj šetnje kod jezerceta.", "/images/seed-izazovi-grad-jezerce.jpg", null, new Location(45.2556, 19.8494), true), 1.4);
        PublishedCityChallengesWithTwoBoundKeyPoints.AttachChallenge(PublishedCityChallengesWithTwoBoundKeyPoints.KeyPoints[0].Id, new KeyPointChallenge(ChallengeKind.Quiz, QuizSeed.RetiredOldTownQuiz.Id), true);
        PublishedCityChallengesWithTwoBoundKeyPoints.AttachChallenge(PublishedCityChallengesWithTwoBoundKeyPoints.KeyPoints[1].Id, new KeyPointChallenge(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id), true);
        PublishedCityChallengesWithTwoBoundKeyPoints.Publish(new TourPricing(TourPricingType.Free, null), [new KeyPointChallenge(ChallengeKind.Quiz, QuizSeed.RetiredOldTownQuiz.Id), new KeyPointChallenge(ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id)]);

        // A closed key point has no alternative, so every plan drops it: the story is shortened when it is secondary and incomplete when it is essential. With one place left the tour cannot be toured.
        PublishedZrenjaninWithClosedSecondaryKeyPoint = new(WellKnownUsers.SecondExplorer, "Mostovi Zrenjanina", "Šetnja vodi od Gradske kuće preko Malog mosta do Gradske bašte, uz priču o reci Begej, starim mostovima i trgovcima koji su gradili centar Zrenjanina.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        PublishedZrenjaninWithClosedSecondaryKeyPoint.AddTransportTime(TransportMode.Walking, 45);
        PublishedZrenjaninWithClosedSecondaryKeyPoint.AddKeyPoint(new KeyPoint("Gradska kuća", "Početak šetnje.", "/images/seed-publishedzrenjaninwithclosedsecondarykeypoint-1.jpg", null, new Location(45.3805, 20.3895), true), 0);
        PublishedZrenjaninWithClosedSecondaryKeyPoint.AddKeyPoint(new KeyPoint("Mali most", "Predah na mostu.", "/images/seed-publishedzrenjaninwithclosedsecondarykeypoint-2.jpg", null, new Location(45.3815, 20.3925), true), 0.3);
        PublishedZrenjaninWithClosedSecondaryKeyPoint.AddKeyPoint(new KeyPoint("Gradska bašta", "Kraj šetnje u bašti.", "/images/seed-publishedzrenjaninwithclosedsecondarykeypoint-3.jpg", null, new Location(45.3835, 20.3955), true), 0.6);
        PublishedZrenjaninWithClosedSecondaryKeyPoint.MarkAsSecondary(PublishedZrenjaninWithClosedSecondaryKeyPoint.KeyPoints[1].Id);
        PublishedZrenjaninWithClosedSecondaryKeyPoint.ChangeAvailability(PublishedZrenjaninWithClosedSecondaryKeyPoint.KeyPoints[1].Id, new Availability([], [], true));
        PublishedZrenjaninWithClosedSecondaryKeyPoint.Publish(new TourPricing(TourPricingType.Free, null), []);

        PublishedZrenjaninWithClosedEssentialKeyPoint = new(WellKnownUsers.SecondExplorer, "Priče sa Begeja", "Šetnja prati tok Begeja od Gradske kuće preko Malog mosta do Gradske bašte, a cela priča o gradu na reci počiva na mostu koji je trenutno zatvoren.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        PublishedZrenjaninWithClosedEssentialKeyPoint.AddTransportTime(TransportMode.Walking, 45);
        PublishedZrenjaninWithClosedEssentialKeyPoint.AddKeyPoint(new KeyPoint("Gradska kuća", "Početak šetnje.", "/images/seed-publishedzrenjaninwithclosedessentialkeypoint-1.jpg", null, new Location(45.3805, 20.3895), true), 0);
        PublishedZrenjaninWithClosedEssentialKeyPoint.AddKeyPoint(new KeyPoint("Mali most", "Predah na mostu.", "/images/seed-publishedzrenjaninwithclosedessentialkeypoint-2.jpg", null, new Location(45.3815, 20.3925), true), 0.3);
        PublishedZrenjaninWithClosedEssentialKeyPoint.AddKeyPoint(new KeyPoint("Gradska bašta", "Kraj šetnje u bašti.", "/images/seed-publishedzrenjaninwithclosedessentialkeypoint-3.jpg", null, new Location(45.3835, 20.3955), true), 0.6);
        PublishedZrenjaninWithClosedEssentialKeyPoint.AddKeyPoint(new KeyPoint("Vodotoranj", "Pogled na grad.", "/images/seed-publishedzrenjaninwithclosedessentialkeypoint-4.jpg", null, new Location(45.3845, 20.3975), false), 0.9);
        PublishedZrenjaninWithClosedEssentialKeyPoint.ChangeAvailability(PublishedZrenjaninWithClosedEssentialKeyPoint.KeyPoints[1].Id, new Availability([], [], true));
        PublishedZrenjaninWithClosedEssentialKeyPoint.ChangeAvailability(PublishedZrenjaninWithClosedEssentialKeyPoint.KeyPoints[3].Id, new Availability([], [], true));
        PublishedZrenjaninWithClosedEssentialKeyPoint.Publish(new TourPricing(TourPricingType.Free, null), []);

        PublishedZrenjaninWithOneOpenKeyPoint = new(WellKnownUsers.SecondExplorer, "Zrenjanin kada svi spavaju", "Šetnja prati tok Begeja od Gradske kuće preko Malog mosta do Gradske bašte, a cela priča o gradu na reci počiva na mostu i bašti koji su trenutno zatvoreni.", TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        PublishedZrenjaninWithOneOpenKeyPoint.AddTransportTime(TransportMode.Walking, 45);
        PublishedZrenjaninWithOneOpenKeyPoint.AddKeyPoint(new KeyPoint("Gradska kuća", "Početak šetnje.", "/images/seed-publishedzrenjaninwithoneopenkeypoint-1.jpg", null, new Location(45.3805, 20.3895), true), 0);
        PublishedZrenjaninWithOneOpenKeyPoint.AddKeyPoint(new KeyPoint("Mali most", "Predah na mostu.", "/images/seed-publishedzrenjaninwithoneopenkeypoint-2.jpg", null, new Location(45.3815, 20.3925), true), 0.3);
        PublishedZrenjaninWithOneOpenKeyPoint.AddKeyPoint(new KeyPoint("Gradska bašta", "Kraj šetnje u bašti.", "/images/seed-publishedzrenjaninwithoneopenkeypoint-3.jpg", null, new Location(45.3835, 20.3955), true), 0.6);
        PublishedZrenjaninWithOneOpenKeyPoint.ChangeAvailability(PublishedZrenjaninWithOneOpenKeyPoint.KeyPoints[1].Id, new Availability([], [], true));
        PublishedZrenjaninWithOneOpenKeyPoint.ChangeAvailability(PublishedZrenjaninWithOneOpenKeyPoint.KeyPoints[2].Id, new Availability([], [], true));
        PublishedZrenjaninWithOneOpenKeyPoint.Publish(new TourPricing(TourPricingType.Free, null), []);

        // Every place is open all year; the second key point has a season over the whole year, so closing it can keep one, and an alternative.
        PublishedKarlovciWithAlternative = new(WellKnownUsers.SecondExplorer, "Karlovačke česme", "Šetnja povezuje česmu Četiri lava, Karlovačku gimnaziju i Kapelu mira, uz priču o pregovorima, školi i ljudima koji su gradili barokne Sremske Karlovce.", TourDifficulty.Easy, ["istorija"], new RecommendedGroupSize(1, 10));
        PublishedKarlovciWithAlternative.AddTransportTime(TransportMode.Walking, 60);
        PublishedKarlovciWithAlternative.AddKeyPoint(new KeyPoint("Četiri lava", "Početak šetnje kod česme.", "/images/seed-karlovci-1.jpg", "Ko popije vodu, vraća se.", new Location(45.2025, 19.9335), true), 0);
        PublishedKarlovciWithAlternative.AddKeyPoint(new KeyPoint("Karlovačka gimnazija", "Najstarija gimnazija.", "/images/seed-karlovci-2.jpg", "Knjige su stizale Dunavom.", new Location(45.2032, 19.9348), true), 0.2);
        PublishedKarlovciWithAlternative.AddKeyPoint(new KeyPoint("Kapela mira", "Kraj šetnje kod kapele.", "/images/seed-karlovci-3.jpg", "Četvora vrata su za četiri strane.", new Location(45.206, 19.94), true), 0.7);
        PublishedKarlovciWithAlternative.ChangeAvailability(PublishedKarlovciWithAlternative.KeyPoints[1].Id, new Availability([new Season(1, 1, 12, 31)], [], false));
        PublishedKarlovciWithAlternative.AddAlternative(PublishedKarlovciWithAlternative.KeyPoints[1].Id, "Patrijaršijski dvor", new Location(45.2028, 19.9328), "Dvor je podignut za manje od tri godine.");
        PublishedKarlovciWithAlternative.Publish(new TourPricing(TourPricingType.Free, null), []);
    }

    public static Tour[] All => [FortressWalk, CityStroll, SecondExplorersTrail, PublishableRiverside, PublishableQuayWithExistingProduct, PublishedVineyards, PublishedMonasteries, PublishedVineyardsByBicycleEasy, PublishedWineAndHeritageWalk, PublishedFortressWithHiddenFirstKeyPoint, PublishedLakes, ArchivedOldTownWalk, DraftWithKeyPoints, DraftWithFullyDetailedKeyPoint, DraftWithAlternatives, DraftNearLocationChallenge, DraftWithBoundLocationChallenge, PublishableWithRetiredQuiz, PublishedSuboticaWithDetails, PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz, PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge, PublishedCityChallengesWithTwoBoundKeyPoints, PublishableLimanWithUnchosenStory, PublishedZrenjaninWithClosedSecondaryKeyPoint, PublishedZrenjaninWithClosedEssentialKeyPoint, PublishedZrenjaninWithOneOpenKeyPoint, PublishedKarlovciWithAlternative];
}
