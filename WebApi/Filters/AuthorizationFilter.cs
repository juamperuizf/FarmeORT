using System.IdentityModel.Tokens.Jwt;
using Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.IdentityModel.Tokens;

namespace WebApi.Filters;

public class AuthorizationFilter : IAuthorizationFilter
{
    private const string BearerPrefix = "Bearer ";

    private readonly TokenValidationParameters _validationParameters;
    private readonly IReadOnlyCollection<Role> _allowedRoles;

    public AuthorizationFilter(TokenValidationParameters validationParameters, IReadOnlyCollection<Role> allowedRoles)
    {
        _validationParameters = validationParameters;
        _allowedRoles = allowedRoles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var header = context.HttpContext.Request.Headers.Authorization.ToString();

        if(string.IsNullOrEmpty(header))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var token = header[BearerPrefix.Length..];
        context.HttpContext.User = new JwtSecurityTokenHandler().ValidateToken(token, _validationParameters, out _);
    }
}
