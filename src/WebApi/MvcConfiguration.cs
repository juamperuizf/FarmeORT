using WebApi.Filters;

namespace WebApi;

public static class MvcConfiguration
{
    public static IMvcBuilder AddFarmeOrtControllers(this IServiceCollection services)
    {
        return services.AddControllers(options =>
        {
            options.Filters.Add<ExceptionFilter>();
            options.Filters.Add(new AuthorizationFilter());
        });
    }
}
