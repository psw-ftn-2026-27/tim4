using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;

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

    static TreasureHuntSeed()
    {
        PublishedDanubeHunt.Publish(new HuntPricing(HuntPricingType.Free, null));

        RetiredOldTownHunt.Publish(new HuntPricing(HuntPricingType.Free, null));
        RetiredOldTownHunt.Retire();
    }

    public static TreasureHunt[] All => [DraftFortressHunt, PublishedDanubeHunt, RetiredOldTownHunt];
}
