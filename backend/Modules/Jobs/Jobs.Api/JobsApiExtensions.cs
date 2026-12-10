using Microsoft.Extensions.DependencyInjection;

namespace Jobs.Api;

public static class JobsApiExtensions
{
    public static IMvcBuilder AddJobsControllers(this IMvcBuilder mvc)
    {
        return mvc.AddApplicationPart(typeof(JobsApiExtensions).Assembly);
    }
}
