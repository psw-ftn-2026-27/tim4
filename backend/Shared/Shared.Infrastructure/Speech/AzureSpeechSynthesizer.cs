using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Shared.Application;
using Shared.Domain.Speech;

namespace Shared.Infrastructure.Speech;

// Asks Azure AI Speech for the audio through its REST API, so no SDK package is needed.
internal sealed class AzureSpeechSynthesizer : ISpeechSynthesizer
{
    // A constant bit rate of 48 kbit/s, so the length of the file gives its duration.
    private const string OutputFormat = "audio-24khz-48kbitrate-mono-mp3";
    private const int BytesPerSecond = 48_000 / 8;

    private static readonly XNamespace Ssml = "http://www.w3.org/2001/10/synthesis";
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(30) };

    private readonly string _key;
    private readonly string _region;

    public AzureSpeechSynthesizer(string key, string region)
    {
        _key = key;
        _region = region;
    }

    public async Task<SynthesizedSpeech> SynthesizeAsync(string text, string voiceCode, double speed)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://{_region}.tts.speech.microsoft.com/cognitiveservices/v1");
        request.Headers.Add("Ocp-Apim-Subscription-Key", _key);
        request.Headers.Add("X-Microsoft-OutputFormat", OutputFormat);
        request.Headers.UserAgent.ParseAdd("explorer");
        request.Content = new StringContent(SsmlOf(text, VoiceNameOf(voiceCode), speed), Encoding.UTF8,
            "application/ssml+xml");

        using var response = await Client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsByteArrayAsync();
        return new SynthesizedSpeech(content, (double)content.Length / BytesPerSecond);
    }

    // XElement escapes the text, so an author's "<" or "&" cannot break the document.
    private static string SsmlOf(string text, string voiceName, double speed) =>
        new XElement(Ssml + "speak",
            new XAttribute("version", "1.0"),
            new XAttribute(XNamespace.Xml + "lang", "sr-Latn-RS"),
            new XElement(Ssml + "voice",
                new XAttribute("name", voiceName),
                new XElement(Ssml + "prosody",
                    new XAttribute("rate", RateOf(speed)),
                    text)))
            .ToString(SaveOptions.DisableFormatting);

    // A relative rate in percent: 1.5 becomes "+50%", 0.5 becomes "-50%".
    private static string RateOf(double speed) =>
        ((speed - 1) * 100).ToString("+0;-0;+0", CultureInfo.InvariantCulture) + "%";

    private static string VoiceNameOf(string voiceCode)
    {
        if (voiceCode == SpeechVoice.Female.Code)
        {
            return "sr-Latn-RS-SophieNeural";
        }
        if (voiceCode == SpeechVoice.Male.Code)
        {
            return "sr-Latn-RS-NicholasNeural";
        }
        throw new ArgumentOutOfRangeException(nameof(voiceCode), voiceCode, "Unknown speech voice.");
    }
}
