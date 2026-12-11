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

    // An attempt can only start in a published hunt, so the attempt that is still in progress in the
    // retired castle hunt is built here, before the hunt is retired. TreasureHuntAttemptSeed lists it.
    // Its times are relative to now, so its deadline for the next challenge has not passed.
    public static readonly TreasureHuntAttempt SecondExplorerCastleAttemptAtLastChallenge;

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
    }

    public static TreasureHunt[] All =>
        [DraftFortressHunt, PublishedDanubeHunt, RetiredOldTownHunt, PublishedBridgeHunt, RetiredCastleHunt, PublishedParkHunt];
}
