using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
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
        var user = Authenticate(context.HttpContext.Request);

        if(user is not null)
        {
            context.HttpContext.User = user;
        }

        if(AllowsAnonymous(context))
        {
            return;
        }

        if(user is null)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        if(!HasAllowedRole(user))
        {
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
        }
    }

    private static bool AllowsAnonymous(AuthorizationFilterContext context)
    {
        return context.ActionDescriptor.EndpointMetadata?.OfType<IAllowAnonymous>().Any() == true;
    }

    private bool HasAllowedRole(ClaimsPrincipal user)
    {
        return _allowedRoles.Count == 0 || _allowedRoles.Any(role => user.IsInRole(role.ToString()));
    }

    private ClaimsPrincipal? Authenticate(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();

        if(!header.StartsWith(BearerPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            return new JwtSecurityTokenHandler().ValidateToken(header[BearerPrefix.Length..], _validationParameters,
                out _);
        }
        catch(Exception exception) when (exception is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }
}
