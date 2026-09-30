using Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.IdentityModel.Tokens;

namespace WebApi.Filters;

public class AuthorizationFilter : IAuthorizationFilter
{
    private readonly TokenValidationParameters _validationParameters;
    private readonly IReadOnlyCollection<Role> _allowedRoles;

    public AuthorizationFilter(TokenValidationParameters validationParameters, IReadOnlyCollection<Role> allowedRoles)
    {
        _validationParameters = validationParameters;
        _allowedRoles = allowedRoles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        context.Result = new UnauthorizedResult();
    }
}
