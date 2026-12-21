using Microsoft.Extensions.DependencyInjection;

namespace Mail.Api;

public static class MailApiExtensions
{
    public static IMvcBuilder AddMailControllers(this IMvcBuilder mvc)
    {
        return mvc.AddApplicationPart(typeof(MailApiExtensions).Assembly);
    }
}
