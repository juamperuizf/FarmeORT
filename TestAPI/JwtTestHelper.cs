using System.Security.Claims;
using System.Text;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace TestAPI;

internal static class JwtTestHelper
{
    internal const string SigningKey = "a-test-only-signing-key-with-over-32-bytes";

    internal static void AllowCurrentUsers(IServiceCollection services)
    {
        var authService = new Mock<IAuthService>();
        authService.Setup(service => service.IsCurrentUser(It.IsAny<Guid>(), It.IsAny<Role>())).Returns(true);
        services.AddSingleton(authService.Object);
    }

    internal static TokenValidationParameters ValidationParameters => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = ClaimTypes.NameIdentifier,
        RoleClaimType = ClaimTypes.Role,
    };
}
