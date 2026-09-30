using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TestAPI;

internal static class TestJwt
{
    internal const string SigningKey = "a-test-only-signing-key-with-over-32-bytes";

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
