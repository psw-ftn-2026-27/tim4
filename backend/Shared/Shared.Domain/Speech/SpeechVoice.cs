namespace Shared.Domain.Speech;

// A voice an author may choose for generated speech. The code is ours and is what a module stores;
// the synthesizer maps it to a voice of the service it uses, so stored data never names the service.
public sealed record SpeechVoice(string Code, string Name)
{
    public const double MinimumSpeed = 0.5;
    public const double MaximumSpeed = 2;

    public static readonly SpeechVoice Female = new("sr-zenski", "Ženski glas");
    public static readonly SpeechVoice Male = new("sr-muski", "Muški glas");

    public static IReadOnlyList<SpeechVoice> All { get; } = [Female, Male];

    public static bool IsKnown(string code) => All.Any(voice => voice.Code == code);
}
