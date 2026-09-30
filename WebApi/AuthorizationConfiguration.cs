using System.Security.Claims;
using System.Text;
using Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using WebApi.Filters;

namespace WebApi;

public static class AuthorizationConfiguration
{
    public static IServiceCollection AddFarmeOrtAuthorization(this IServiceCollection services, string signingKey)
    {
        services.AddSingleton(new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role,
        });

        services.Configure<MvcOptions>(options => options.Filters.Add(new TypeFilterAttribute(
            typeof(AuthorizationFilter))
        {
            Arguments = [Array.Empty<Role>()],
        }));

        return services;
    }
}
