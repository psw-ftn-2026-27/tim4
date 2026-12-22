using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application;

namespace Shared.Infrastructure.Speech;

public static class SpeechSynthesisExtensions
{
    // With a key in Speech:Key the real service speaks; without one, the silent stand-in does.
    public static IServiceCollection AddSpeechSynthesis(this IServiceCollection services, IConfiguration configuration)
    {
        var key = configuration["Speech:Key"];
        if (string.IsNullOrWhiteSpace(key))
        {
            return services.AddSingleton<ISpeechSynthesizer, SilentSpeechSynthesizer>();
        }

        var region = configuration["Speech:Region"];
        if (string.IsNullOrWhiteSpace(region))
        {
            throw new InvalidOperationException("Speech:Region must be set when Speech:Key is set.");
        }
        return services.AddSingleton<ISpeechSynthesizer>(new AzureSpeechSynthesizer(key, region));
    }
}
