namespace WebApi;

public static class CorsConfiguration
{
    public static IServiceCollection AddFarmeOrtCors(this IServiceCollection services, IConfiguration configuration)
    {
        return services.AddCors();
    }
}
