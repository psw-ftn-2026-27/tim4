using Games.Domain.Badges;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class TreasureHuntSeed
{
    public static readonly TreasureHunt DraftFortressHunt = new(
        "Blago Petrovaradina", "Prati tragove od tvrđave do Dunava.", 300,
        new HuntQuiz(
        [
            new HuntQuestion("Kako se zove čuveni sat na tvrđavi?", [new AnswerOption("Sahat kula", true), new AnswerOption("Toranj sveta", false)]),
            new HuntQuestion("Iznad koje reke se nalazi tvrđava?", [new AnswerOption("Dunav", true), new AnswerOption("Sava", false), new AnswerOption("Tisa", false)]),
            new HuntQuestion("Šta se nalazi ispod tvrđave?", [new AnswerOption("Podzemne galerije", true), new AnswerOption("Rudnik zlata", false)]),
            new HuntQuestion("Koji festivali se održavaju na tvrđavi?", [new AnswerOption("Exit", true), new AnswerOption("Guča", false), new AnswerOption("Tvrđava teatar", true)])
        ], new Location(45.2517, 19.8628), 150),
        [
            new HuntLocationChallenge(new ChallengeLocation(45.2530, 19.8610),
            [
                new HiddenLocation(new ChallengeLocation(45.2535, 19.8615), "/images/hunt-gate.png"),
                new HiddenLocation(new ChallengeLocation(45.2538, 19.8620), "/images/hunt-tower.png")
            ]),
            new HuntLocationChallenge(new ChallengeLocation(45.2560, 19.8580),
                [new HiddenLocation(new ChallengeLocation(45.2565, 19.8585), "/images/hunt-bridge.png")]),
            new HuntLocationChallenge(new ChallengeLocation(45.2590, 19.8550),
                [new HiddenLocation(new ChallengeLocation(45.2595, 19.8555), "/images/hunt-quay.png")])
        ]);

    public static readonly TreasureHunt PublishedDanubeHunt = new(
        "Blago Štranda", "Prati tragove od plaže do ostrva.", 400,
        new HuntQuiz(
        [
            new HuntQuestion("Kako se zove gradska plaža?", [new AnswerOption("Štrand", true), new AnswerOption("Ada", false)]),
            new HuntQuestion("Koji most vodi ka Fruškoj gori?", [new AnswerOption("Most slobode", true), new AnswerOption("Žeželjev most", false)]),
            new HuntQuestion("Koje ostrvo je na Dunavu?", [new AnswerOption("Ribarsko ostrvo", true), new AnswerOption("Ada Ciganlija", false)]),
            new HuntQuestion("Šta se vidi sa keja?", [new AnswerOption("Tvrđava", true), new AnswerOption("Avala", false)])
        ], new Location(45.2441, 19.8508), 120),
        [
            new HuntLocationChallenge(new ChallengeLocation(45.2461, 19.8508),
                [new HiddenLocation(new ChallengeLocation(45.2465, 19.8512), "/images/hunt-beach.png")]),
            new HuntLocationChallenge(new ChallengeLocation(45.2481, 19.8508),
                [new HiddenLocation(new ChallengeLocation(45.2485, 19.8512), "/images/hunt-island.png")])
        ]);

    public static readonly TreasureHunt RetiredOldTownHunt = new(
        "Blago Starog grada", "Prati tragove kroz stari grad.", 200,
        new HuntQuiz(
        [
            new HuntQuestion("Kako se zove glavni trg?", [new AnswerOption("Trg slobode", true), new AnswerOption("Terazije", false)]),
            new HuntQuestion("Koja crkva je na trgu?", [new AnswerOption("Katedrala", true), new AnswerOption("Saborna crkva", false)]),
            new HuntQuestion("Koja ulica je pešačka zona?", [new AnswerOption("Zmaj Jovina", true), new AnswerOption("Knez Mihailova", false)]),
            new HuntQuestion("Šta stoji ispred gradske kuće?", [new AnswerOption("Spomenik Miletiću", true), new AnswerOption("Fontana", false)])
        ], new Location(45.2551, 19.8452), 100),
        [
            new HuntLocationChallenge(new ChallengeLocation(45.2555, 19.8445),
                [new HiddenLocation(new ChallengeLocation(45.2558, 19.8448), "/images/hunt-square.png")]),
            new HuntLocationChallenge(new ChallengeLocation(45.2565, 19.8460),
                [new HiddenLocation(new ChallengeLocation(45.2568, 19.8463), "/images/hunt-street.png")])
        ]);

    public static readonly TreasureHunt PublishedBridgeHunt = new(
        "Blago mostova", "Prati tragove od mosta do mosta.", 250,
        new HuntQuiz(
        [
            new HuntQuestion("Koji most je najstariji u gradu?", [new AnswerOption("Varadinski most", true), new AnswerOption("Most slobode", false)]),
            new HuntQuestion("Koji most je srušen 1999. godine?", [new AnswerOption("Žeželjev most", true), new AnswerOption("Ada most", false)]),
            new HuntQuestion("Koliko stubova ima Most slobode?", [new AnswerOption("Dva", true), new AnswerOption("Pet", false)]),
            new HuntQuestion("Preko koje reke vode mostovi?", [new AnswerOption("Dunav", true), new AnswerOption("Morava", false)])
        ], new Location(45.2492, 19.8640), 100),
        [
            new HuntLocationChallenge(new ChallengeLocation(45.2500, 19.8650),
                [new HiddenLocation(new ChallengeLocation(45.2503, 19.8653), "/images/hunt-varadin-bridge.png")]),
            new HuntLocationChallenge(new ChallengeLocation(45.2380, 19.8420),
                [new HiddenLocation(new ChallengeLocation(45.2383, 19.8423), "/images/hunt-liberty-bridge.png")])
        ]);

    public static readonly TreasureHunt RetiredCastleHunt = new(
        "Blago dvorca", "Prati tragove kroz park do dvorca.", 350,
        new HuntQuiz(
        [
            new HuntQuestion("Kako se zove dvorac kod Novog Sada?", [new AnswerOption("Dvorac Dunđerski", true), new AnswerOption("Dvorac Kulpin", false)]),
            new HuntQuestion("Šta okružuje dvorac?", [new AnswerOption("Park", true), new AnswerOption("Pustinja", false)]),
            new HuntQuestion("U kom veku je dvorac sagrađen?", [new AnswerOption("Devetnaestom", true), new AnswerOption("Dvadesetom", false)]),
            new HuntQuestion("Šta je dvorac danas?", [new AnswerOption("Muzej", true), new AnswerOption("Fabrika", false)])
        ], new Location(45.2700, 19.8200), 100),
        [
            new HuntLocationChallenge(new ChallengeLocation(45.2710, 19.8210),
                [new HiddenLocation(new ChallengeLocation(45.2713, 19.8213), "/images/hunt-castle-park.png")]),
            new HuntLocationChallenge(new ChallengeLocation(45.2720, 19.8220),
                [new HiddenLocation(new ChallengeLocation(45.2723, 19.8223), "/images/hunt-castle-gate.png")])
        ]);

    public static readonly TreasureHunt PublishedParkHunt = new(
        "Blago Dunavskog parka", "Prati tragove kroz park do jezera.", 150,
        new HuntQuiz(
        [
            new HuntQuestion("Kako se zove park u centru grada?", [new AnswerOption("Dunavski park", true), new AnswerOption("Kalemegdan", false)]),
            new HuntQuestion("Šta se nalazi u parku?", [new AnswerOption("Jezerce", true), new AnswerOption("Planina", false)]),
            new HuntQuestion("Koje ptice plivaju na jezercetu?", [new AnswerOption("Labudovi", true), new AnswerOption("Pingvini", false)]),
            new HuntQuestion("Uz koju ulicu je park?", [new AnswerOption("Dunavska", true), new AnswerOption("Knez Mihailova", false)])
        ], new Location(45.2555, 19.8520), 100),
        [
            new HuntLocationChallenge(new ChallengeLocation(45.2560, 19.8525),
                [new HiddenLocation(new ChallengeLocation(45.2563, 19.8528), "/images/hunt-park-lake.png")]),
            new HuntLocationChallenge(new ChallengeLocation(45.2570, 19.8535),
                [new HiddenLocation(new ChallengeLocation(45.2573, 19.8538), "/images/hunt-park-statue.png")])
        ]);

    public static readonly TreasureHunt RetiredLakeHunt = new(
        "Blago jezera", "Prati tragove oko jezera.", 220,
        new HuntQuiz(
        [
            new HuntQuestion("Kako se zove jezero kod Novog Sada?", [new AnswerOption("Šodroš", true), new AnswerOption("Palić", false)]),
            new HuntQuestion("Šta raste uz obalu?", [new AnswerOption("Trska", true), new AnswerOption("Kaktus", false)]),
            new HuntQuestion("Koje ptice gnezde uz jezero?", [new AnswerOption("Čaplje", true), new AnswerOption("Pingvini", false)]),
            new HuntQuestion("Čime se plovi po jezeru?", [new AnswerOption("Čamcem", true), new AnswerOption("Trajektom", false)])
        ], new Location(45.2400, 19.8700), 100),
        [
            new HuntLocationChallenge(new ChallengeLocation(45.2410, 19.8710),
                [new HiddenLocation(new ChallengeLocation(45.2413, 19.8713), "/images/hunt-lake-pier.png")]),
            new HuntLocationChallenge(new ChallengeLocation(45.2420, 19.8720),
                [new HiddenLocation(new ChallengeLocation(45.2423, 19.8723), "/images/hunt-lake-reeds.png")])
        ]);

    public static readonly TreasureHunt ArchivedVineyardHunt = new(
        "Blago vinograda", "Prati tragove kroz vinograde Fruške gore.", 280,
        new HuntQuiz(
        [
            new HuntQuestion("Na kojoj planini su vinogradi?", [new AnswerOption("Fruška gora", true), new AnswerOption("Kopaonik", false)]),
            new HuntQuestion("Koje vino je poznato u Sremskim Karlovcima?", [new AnswerOption("Bermet", true), new AnswerOption("Prosek", false)]),
            new HuntQuestion("Kada je berba grožđa?", [new AnswerOption("U jesen", true), new AnswerOption("U proleće", false)]),
            new HuntQuestion("Gde se čuva vino?", [new AnswerOption("U podrumu", true), new AnswerOption("Na tavanu", false)])
        ], new Location(45.2030, 19.9330), 100),
        [
            new HuntLocationChallenge(new ChallengeLocation(45.2040, 19.9340),
                [new HiddenLocation(new ChallengeLocation(45.2043, 19.9343), "/images/hunt-vineyard-cellar.png")]),
            new HuntLocationChallenge(new ChallengeLocation(45.2050, 19.9350),
                [new HiddenLocation(new ChallengeLocation(45.2053, 19.9353), "/images/hunt-vineyard-hill.png")])
        ]);

    // An attempt can only start in a published hunt, so the attempt that is still in progress in the
    // retired castle hunt is built here, before the hunt is retired. TreasureHuntAttemptSeed lists it.
    // Its times are relative to now, so its deadline for the next challenge has not passed.
    public static readonly TreasureHuntAttempt SecondExplorerCastleAttemptAtLastChallenge;

    // The lake hunt is retired with four completed attempts and none in progress, so archiving it awards three badges.
    // Two of its explorers are not among WellKnownUsers: archiving needs no user data.
    public static readonly Guid ThirdExplorer = Guid.Parse("20000000-0000-0000-0000-0000000000a3");
    public static readonly Guid FourthExplorer = Guid.Parse("20000000-0000-0000-0000-0000000000a4");
    public static readonly TreasureHuntAttempt SecondExplorerLakeAttemptCompletedInFortyMinutes;
    public static readonly TreasureHuntAttempt ExplorerLakeAttemptCompletedInFiftyMinutes;
    public static readonly TreasureHuntAttempt ThirdExplorerLakeAttemptCompletedInSeventyMinutes;
    public static readonly TreasureHuntAttempt FourthExplorerLakeAttemptCompletedInNinetyMinutes;

    // The vineyard hunt is archived with two completed attempts, so its badges are gold and silver. BadgeSeed lists them.
    public static readonly TreasureHuntAttempt ExplorerVineyardAttemptCompletedInThirtyMinutes;
    public static readonly TreasureHuntAttempt SecondExplorerVineyardAttemptCompletedInSixtyMinutes;
    public static readonly Badge ExplorerVineyardGoldBadge;
    public static readonly Badge SecondExplorerVineyardSilverBadge;

    static TreasureHuntSeed()
    {
        var now = DateTime.UtcNow;
        PublishedDanubeHunt.Publish(new HuntPricing(HuntPricingType.Free, null));

        RetiredOldTownHunt.Publish(new HuntPricing(HuntPricingType.Free, null));
        RetiredOldTownHunt.Retire();

        PublishedBridgeHunt.Publish(new HuntPricing(HuntPricingType.Free, null));

        PublishedParkHunt.Publish(new HuntPricing(HuntPricingType.Free, null));

        RetiredCastleHunt.Publish(new HuntPricing(HuntPricingType.Free, null));
        SecondExplorerCastleAttemptAtLastChallenge = RetiredCastleHunt.StartAttempt(WellKnownUsers.SecondExplorer,
            RetiredCastleHunt.StartPoint(), now.AddHours(-2));
        SecondExplorerCastleAttemptAtLastChallenge.AnswerQuestion(RetiredCastleHunt, RetiredCastleHunt.Quiz.Questions[0].Id, [0],
            now.AddHours(-2).AddMinutes(5));
        SecondExplorerCastleAttemptAtLastChallenge.AnswerQuestion(RetiredCastleHunt, RetiredCastleHunt.Quiz.Questions[1].Id, [0],
            now.AddHours(-2).AddMinutes(10));
        SecondExplorerCastleAttemptAtLastChallenge.AnswerQuestion(RetiredCastleHunt, RetiredCastleHunt.Quiz.Questions[2].Id, [0],
            now.AddHours(-2).AddMinutes(15));
        SecondExplorerCastleAttemptAtLastChallenge.AnswerQuestion(RetiredCastleHunt, RetiredCastleHunt.Quiz.Questions[3].Id, [0],
            now.AddHours(-2).AddMinutes(20));
        SecondExplorerCastleAttemptAtLastChallenge.CheckLocation(RetiredCastleHunt,
            RetiredCastleHunt.LocationChallenges[0].HiddenLocations[0].PointId,
            RetiredCastleHunt.LocationChallenges[0].HiddenLocations[0].Location(),
            now.AddHours(-1));
        RetiredCastleHunt.Retire();

        RetiredLakeHunt.Publish(new HuntPricing(HuntPricingType.Free, null));
        SecondExplorerLakeAttemptCompletedInFortyMinutes = RetiredLakeHunt.StartAttempt(WellKnownUsers.SecondExplorer,
            RetiredLakeHunt.StartPoint(), new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc));
        SecondExplorerLakeAttemptCompletedInFortyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 12, 3, 9, 1, 0, DateTimeKind.Utc));
        SecondExplorerLakeAttemptCompletedInFortyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[1].Id, [0],
            new DateTime(2026, 12, 3, 9, 2, 0, DateTimeKind.Utc));
        SecondExplorerLakeAttemptCompletedInFortyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[2].Id, [0],
            new DateTime(2026, 12, 3, 9, 3, 0, DateTimeKind.Utc));
        SecondExplorerLakeAttemptCompletedInFortyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[3].Id, [0],
            new DateTime(2026, 12, 3, 9, 4, 0, DateTimeKind.Utc));
        SecondExplorerLakeAttemptCompletedInFortyMinutes.CheckLocation(RetiredLakeHunt, RetiredLakeHunt.LocationChallenges[0].HiddenLocations[0].PointId,
            RetiredLakeHunt.LocationChallenges[0].HiddenLocations[0].Location(), new DateTime(2026, 12, 3, 9, 10, 0, DateTimeKind.Utc));
        SecondExplorerLakeAttemptCompletedInFortyMinutes.CheckLocation(RetiredLakeHunt, RetiredLakeHunt.LocationChallenges[1].HiddenLocations[0].PointId,
            RetiredLakeHunt.LocationChallenges[1].HiddenLocations[0].Location(), new DateTime(2026, 12, 3, 9, 40, 0, DateTimeKind.Utc));
        ExplorerLakeAttemptCompletedInFiftyMinutes = RetiredLakeHunt.StartAttempt(WellKnownUsers.Explorer,
            RetiredLakeHunt.StartPoint(), new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));
        ExplorerLakeAttemptCompletedInFiftyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 12, 3, 10, 1, 0, DateTimeKind.Utc));
        ExplorerLakeAttemptCompletedInFiftyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[1].Id, [0],
            new DateTime(2026, 12, 3, 10, 2, 0, DateTimeKind.Utc));
        ExplorerLakeAttemptCompletedInFiftyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[2].Id, [0],
            new DateTime(2026, 12, 3, 10, 3, 0, DateTimeKind.Utc));
        ExplorerLakeAttemptCompletedInFiftyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[3].Id, [0],
            new DateTime(2026, 12, 3, 10, 4, 0, DateTimeKind.Utc));
        ExplorerLakeAttemptCompletedInFiftyMinutes.CheckLocation(RetiredLakeHunt, RetiredLakeHunt.LocationChallenges[0].HiddenLocations[0].PointId,
            RetiredLakeHunt.LocationChallenges[0].HiddenLocations[0].Location(), new DateTime(2026, 12, 3, 10, 10, 0, DateTimeKind.Utc));
        ExplorerLakeAttemptCompletedInFiftyMinutes.CheckLocation(RetiredLakeHunt, RetiredLakeHunt.LocationChallenges[1].HiddenLocations[0].PointId,
            RetiredLakeHunt.LocationChallenges[1].HiddenLocations[0].Location(), new DateTime(2026, 12, 3, 10, 50, 0, DateTimeKind.Utc));
        ThirdExplorerLakeAttemptCompletedInSeventyMinutes = RetiredLakeHunt.StartAttempt(ThirdExplorer,
            RetiredLakeHunt.StartPoint(), new DateTime(2026, 12, 3, 11, 0, 0, DateTimeKind.Utc));
        ThirdExplorerLakeAttemptCompletedInSeventyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 12, 3, 11, 1, 0, DateTimeKind.Utc));
        ThirdExplorerLakeAttemptCompletedInSeventyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[1].Id, [0],
            new DateTime(2026, 12, 3, 11, 2, 0, DateTimeKind.Utc));
        ThirdExplorerLakeAttemptCompletedInSeventyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[2].Id, [0],
            new DateTime(2026, 12, 3, 11, 3, 0, DateTimeKind.Utc));
        ThirdExplorerLakeAttemptCompletedInSeventyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[3].Id, [0],
            new DateTime(2026, 12, 3, 11, 4, 0, DateTimeKind.Utc));
        ThirdExplorerLakeAttemptCompletedInSeventyMinutes.CheckLocation(RetiredLakeHunt, RetiredLakeHunt.LocationChallenges[0].HiddenLocations[0].PointId,
            RetiredLakeHunt.LocationChallenges[0].HiddenLocations[0].Location(), new DateTime(2026, 12, 3, 11, 10, 0, DateTimeKind.Utc));
        ThirdExplorerLakeAttemptCompletedInSeventyMinutes.CheckLocation(RetiredLakeHunt, RetiredLakeHunt.LocationChallenges[1].HiddenLocations[0].PointId,
            RetiredLakeHunt.LocationChallenges[1].HiddenLocations[0].Location(), new DateTime(2026, 12, 3, 12, 10, 0, DateTimeKind.Utc));
        FourthExplorerLakeAttemptCompletedInNinetyMinutes = RetiredLakeHunt.StartAttempt(FourthExplorer,
            RetiredLakeHunt.StartPoint(), new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc));
        FourthExplorerLakeAttemptCompletedInNinetyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 12, 3, 12, 1, 0, DateTimeKind.Utc));
        FourthExplorerLakeAttemptCompletedInNinetyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[1].Id, [0],
            new DateTime(2026, 12, 3, 12, 2, 0, DateTimeKind.Utc));
        FourthExplorerLakeAttemptCompletedInNinetyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[2].Id, [0],
            new DateTime(2026, 12, 3, 12, 3, 0, DateTimeKind.Utc));
        FourthExplorerLakeAttemptCompletedInNinetyMinutes.AnswerQuestion(RetiredLakeHunt, RetiredLakeHunt.Quiz.Questions[3].Id, [0],
            new DateTime(2026, 12, 3, 12, 4, 0, DateTimeKind.Utc));
        FourthExplorerLakeAttemptCompletedInNinetyMinutes.CheckLocation(RetiredLakeHunt, RetiredLakeHunt.LocationChallenges[0].HiddenLocations[0].PointId,
            RetiredLakeHunt.LocationChallenges[0].HiddenLocations[0].Location(), new DateTime(2026, 12, 3, 12, 10, 0, DateTimeKind.Utc));
        FourthExplorerLakeAttemptCompletedInNinetyMinutes.CheckLocation(RetiredLakeHunt, RetiredLakeHunt.LocationChallenges[1].HiddenLocations[0].PointId,
            RetiredLakeHunt.LocationChallenges[1].HiddenLocations[0].Location(), new DateTime(2026, 12, 3, 13, 30, 0, DateTimeKind.Utc));
        RetiredLakeHunt.Retire();

        ArchivedVineyardHunt.Publish(new HuntPricing(HuntPricingType.Free, null));
        ExplorerVineyardAttemptCompletedInThirtyMinutes = ArchivedVineyardHunt.StartAttempt(WellKnownUsers.Explorer,
            ArchivedVineyardHunt.StartPoint(), new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc));
        ExplorerVineyardAttemptCompletedInThirtyMinutes.AnswerQuestion(ArchivedVineyardHunt, ArchivedVineyardHunt.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 12, 4, 9, 1, 0, DateTimeKind.Utc));
        ExplorerVineyardAttemptCompletedInThirtyMinutes.AnswerQuestion(ArchivedVineyardHunt, ArchivedVineyardHunt.Quiz.Questions[1].Id, [0],
            new DateTime(2026, 12, 4, 9, 2, 0, DateTimeKind.Utc));
        ExplorerVineyardAttemptCompletedInThirtyMinutes.AnswerQuestion(ArchivedVineyardHunt, ArchivedVineyardHunt.Quiz.Questions[2].Id, [0],
            new DateTime(2026, 12, 4, 9, 3, 0, DateTimeKind.Utc));
        ExplorerVineyardAttemptCompletedInThirtyMinutes.AnswerQuestion(ArchivedVineyardHunt, ArchivedVineyardHunt.Quiz.Questions[3].Id, [0],
            new DateTime(2026, 12, 4, 9, 4, 0, DateTimeKind.Utc));
        ExplorerVineyardAttemptCompletedInThirtyMinutes.CheckLocation(ArchivedVineyardHunt, ArchivedVineyardHunt.LocationChallenges[0].HiddenLocations[0].PointId,
            ArchivedVineyardHunt.LocationChallenges[0].HiddenLocations[0].Location(), new DateTime(2026, 12, 4, 9, 10, 0, DateTimeKind.Utc));
        ExplorerVineyardAttemptCompletedInThirtyMinutes.CheckLocation(ArchivedVineyardHunt, ArchivedVineyardHunt.LocationChallenges[1].HiddenLocations[0].PointId,
            ArchivedVineyardHunt.LocationChallenges[1].HiddenLocations[0].Location(), new DateTime(2026, 12, 4, 9, 30, 0, DateTimeKind.Utc));
        SecondExplorerVineyardAttemptCompletedInSixtyMinutes = ArchivedVineyardHunt.StartAttempt(WellKnownUsers.SecondExplorer,
            ArchivedVineyardHunt.StartPoint(), new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc));
        SecondExplorerVineyardAttemptCompletedInSixtyMinutes.AnswerQuestion(ArchivedVineyardHunt, ArchivedVineyardHunt.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 12, 4, 10, 1, 0, DateTimeKind.Utc));
        SecondExplorerVineyardAttemptCompletedInSixtyMinutes.AnswerQuestion(ArchivedVineyardHunt, ArchivedVineyardHunt.Quiz.Questions[1].Id, [0],
            new DateTime(2026, 12, 4, 10, 2, 0, DateTimeKind.Utc));
        SecondExplorerVineyardAttemptCompletedInSixtyMinutes.AnswerQuestion(ArchivedVineyardHunt, ArchivedVineyardHunt.Quiz.Questions[2].Id, [0],
            new DateTime(2026, 12, 4, 10, 3, 0, DateTimeKind.Utc));
        SecondExplorerVineyardAttemptCompletedInSixtyMinutes.AnswerQuestion(ArchivedVineyardHunt, ArchivedVineyardHunt.Quiz.Questions[3].Id, [0],
            new DateTime(2026, 12, 4, 10, 4, 0, DateTimeKind.Utc));
        SecondExplorerVineyardAttemptCompletedInSixtyMinutes.CheckLocation(ArchivedVineyardHunt, ArchivedVineyardHunt.LocationChallenges[0].HiddenLocations[0].PointId,
            ArchivedVineyardHunt.LocationChallenges[0].HiddenLocations[0].Location(), new DateTime(2026, 12, 4, 10, 10, 0, DateTimeKind.Utc));
        SecondExplorerVineyardAttemptCompletedInSixtyMinutes.CheckLocation(ArchivedVineyardHunt, ArchivedVineyardHunt.LocationChallenges[1].HiddenLocations[0].PointId,
            ArchivedVineyardHunt.LocationChallenges[1].HiddenLocations[0].Location(), new DateTime(2026, 12, 4, 11, 0, 0, DateTimeKind.Utc));
        ArchivedVineyardHunt.Retire();
        var vineyardBadges = new HuntArchiving().Archive(ArchivedVineyardHunt,
            [ExplorerVineyardAttemptCompletedInThirtyMinutes, SecondExplorerVineyardAttemptCompletedInSixtyMinutes],
            new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc));
        ExplorerVineyardGoldBadge = vineyardBadges[0];
        SecondExplorerVineyardSilverBadge = vineyardBadges[1];
    }

    public static TreasureHunt[] All =>
        [
            DraftFortressHunt, PublishedDanubeHunt, RetiredOldTownHunt, PublishedBridgeHunt, RetiredCastleHunt, PublishedParkHunt,
            RetiredLakeHunt, ArchivedVineyardHunt
        ];
}
