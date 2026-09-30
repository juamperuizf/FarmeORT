using System.Security.Claims;
using DataAccess.Security;
using Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using WebApi.Filters;

namespace TestAPI;

[TestClass]
public class AuthorizationFilterUnitTests
{
    [TestMethod]
    public void Should_ReturnUnauthorized_When_AuthorizationHeaderIsMissing()
    {
        var filter = new AuthorizationFilter(TestJwt.ValidationParameters, []);
        var context = CreateContext();

        filter.OnAuthorization(context);

        Assert.IsInstanceOfType<UnauthorizedResult>(context.Result);
    }

    [TestMethod]
    public void Should_AuthenticateUser_When_TokenIsValid()
    {
        var userId = Guid.NewGuid();
        var token = new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(userId, Role.Organizer);
        var filter = new AuthorizationFilter(TestJwt.ValidationParameters, []);
        var context = CreateContext($"Bearer {token}");

        filter.OnAuthorization(context);

        var user = context.HttpContext.User;
        Assert.IsNull(context.Result);
        Assert.IsTrue(user.Identity!.IsAuthenticated);
        Assert.AreEqual(userId.ToString(), user.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.IsTrue(user.IsInRole(nameof(Role.Organizer)));
    }

    private static AuthorizationFilterContext CreateContext(string? authorizationHeader = null)
    {
        var httpContext = new DefaultHttpContext();
        if(authorizationHeader is not null)
        {
            httpContext.Request.Headers.Authorization = authorizationHeader;
        }

        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        return new AuthorizationFilterContext(actionContext, []);
    }
}
