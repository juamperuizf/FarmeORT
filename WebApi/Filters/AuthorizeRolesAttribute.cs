using Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthorizeRolesAttribute : TypeFilterAttribute
{
    public AuthorizeRolesAttribute(params Role[] roles)
        : base(typeof(AuthorizationFilter))
    {
        Arguments = [roles];
    }
}
