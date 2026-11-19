using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.IdentityModel.Tokens;

namespace WebApi.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthorizationFilter(params Role[] allowedRoles) : Attribute, IAuthorizationFilter
{
    private const string BearerPrefix = "Bearer ";

    private readonly IReadOnlyCollection<Role> _allowedRoles = allowedRoles;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var validationParameters = context.HttpContext.RequestServices
            .GetRequiredService<TokenValidationParameters>();
        var user = Authenticate(context.HttpContext.Request, validationParameters);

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
            context.HttpContext.Response.Headers.WWWAuthenticate = "Bearer";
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

    private static ClaimsPrincipal? Authenticate(HttpRequest request, TokenValidationParameters validationParameters)
    {
        var header = request.Headers.Authorization.ToString();

        if(!header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            var user = new JwtSecurityTokenHandler().ValidateToken(header[BearerPrefix.Length..], validationParameters,
                out _);
            if(!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) || userId == Guid.Empty
               || !Enum.TryParse<Role>(user.FindFirstValue(ClaimTypes.Role), out var role)
               || !Enum.IsDefined(role))
            {
                return null;
            }

            var authService = request.HttpContext.RequestServices.GetRequiredService<IAuthService>();
            return authService.IsCurrentUser(userId, role) ? user : null;
        }
        catch(SecurityTokenException)
        {
            return null;
        }
        catch(ArgumentException)
        {
            return null;
        }
    }

    private bool HasAllowedRole(ClaimsPrincipal user)
    {
        return _allowedRoles.Count == 0 || _allowedRoles.Any(role => user.IsInRole(role.ToString()));
    }
}
