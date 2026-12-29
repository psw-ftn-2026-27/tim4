using Microsoft.Extensions.DependencyInjection;

namespace CodeMap.Api;

public static class CodeMapApiExtensions
{
    public static IMvcBuilder AddCodeMapControllers(this IMvcBuilder mvc)
    {
        return mvc.AddApplicationPart(typeof(CodeMapApiExtensions).Assembly);
    }
}
