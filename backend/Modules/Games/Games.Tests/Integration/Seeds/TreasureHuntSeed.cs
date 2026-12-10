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

    public static TreasureHunt[] All => [DraftFortressHunt];
}
