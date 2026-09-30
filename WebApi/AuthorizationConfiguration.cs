using System.Security.Claims;
using System.Text;
using Domain.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.IdentityModel.Tokens;
using WebApi.Filters;

namespace WebApi;

public static class AuthorizationConfiguration
{
    public const string PlayerOnly = "PlayerOnly";

    public const string OrganizerOnly = "OrganizerOnly";
    public const string AdministratorOnly = "AdministratorOnly";

    public static IServiceCollection AddFarmeOrtAuthorization(this IServiceCollection services, string signingKey)
    {
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role,
        };
        services.AddSingleton(validationParameters);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => options.TokenValidationParameters = validationParameters);

        services.AddAuthorization(options =>
        {
            options.AddPolicy(PlayerOnly, policy => policy
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .RequireRole("Player"));

            options.AddPolicy(OrganizerOnly, policy => policy
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .RequireRole("Organizer"));

            options.AddPolicy(AdministratorOnly, policy => policy
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .RequireRole("Administrator"));
        });

        services.Configure<MvcOptions>(options =>
        {
            var policy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .Build();
            options.Filters.Add(new AuthorizeFilter(policy));
            options.Filters.Add(new TypeFilterAttribute(typeof(AuthorizationFilter))
            {
                Arguments = [Array.Empty<Role>()],
            });
        });

        return services;
    }
}
