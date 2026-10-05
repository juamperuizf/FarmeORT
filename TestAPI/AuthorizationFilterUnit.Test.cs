using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DataAccess.Security;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Moq;
using WebApi.Filters;

namespace TestAPI;

[TestClass]
public class AuthorizationFilterUnitTests
{
    [TestMethod]
    public void Should_ReturnUnauthorized_When_AuthorizationHeaderIsMissing()
    {
        var filter = new AuthorizationFilter();
        var context = CreateContext();

        filter.OnAuthorization(context);

        Assert.IsInstanceOfType<UnauthorizedResult>(context.Result);
    }

    [TestMethod]
    public void Should_AuthenticateUser_When_TokenIsValid()
    {
        var userId = Guid.NewGuid();
        var token = new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(userId, Role.Organizer);
        var filter = new AuthorizationFilter();
        var context = CreateContext($"Bearer {token}");

        filter.OnAuthorization(context);

        var user = context.HttpContext.User;
        Assert.IsNull(context.Result);
        Assert.IsTrue(user.Identity!.IsAuthenticated);
        Assert.AreEqual(userId.ToString(), user.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.IsTrue(user.IsInRole(nameof(Role.Organizer)));
    }

    [TestMethod]
    [DataRow("Basic abc")]
    [DataRow("Bearer")]
    [DataRow("Bearer not-a-jwt")]
    public void Should_ReturnUnauthorized_When_AuthorizationHeaderIsMalformed(string header)
    {
        var filter = new AuthorizationFilter();
        var context = CreateContext(header);

        filter.OnAuthorization(context);

        Assert.IsInstanceOfType<UnauthorizedResult>(context.Result);
        Assert.IsFalse(context.HttpContext.User.Identity!.IsAuthenticated);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenSignatureIsInvalid()
    {
        var token = new JwtTokenGenerator("a-different-test-signing-key-over-32-bytes")
            .GenerateToken(Guid.NewGuid(), Role.Organizer);
        var filter = new AuthorizationFilter();
        var context = CreateContext($"Bearer {token}");

        filter.OnAuthorization(context);

        Assert.IsInstanceOfType<UnauthorizedResult>(context.Result);
        Assert.IsFalse(context.HttpContext.User.Identity!.IsAuthenticated);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenHasExpired()
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwt.SigningKey)), SecurityAlgorithms.HmacSha256);
        var expiredToken = new JwtSecurityToken(
            claims: [new Claim(ClaimTypes.Role, nameof(Role.Organizer))],
            notBefore: DateTime.UtcNow.AddMinutes(-2),
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: credentials);
        var filter = new AuthorizationFilter();
        var context = CreateContext($"Bearer {new JwtSecurityTokenHandler().WriteToken(expiredToken)}");

        filter.OnAuthorization(context);

        Assert.IsInstanceOfType<UnauthorizedResult>(context.Result);
        Assert.IsFalse(context.HttpContext.User.Identity!.IsAuthenticated);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbidden_When_RoleIsNotAllowed(Role tokenRole)
    {
        var token = new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), tokenRole);
        var filter = new AuthorizationFilter(Role.Organizer);
        var context = CreateContext($"Bearer {token}");

        filter.OnAuthorization(context);

        Assert.IsInstanceOfType<StatusCodeResult>(context.Result);
        Assert.AreEqual(StatusCodes.Status403Forbidden, ((StatusCodeResult)context.Result).StatusCode);
    }

    [TestMethod]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_AllowRequest_When_RoleIsAmongAllowedRoles(Role tokenRole)
    {
        var token = new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), tokenRole);
        var filter = new AuthorizationFilter(Role.Organizer, Role.Administrator);
        var context = CreateContext($"Bearer {token}");

        filter.OnAuthorization(context);

        Assert.IsNull(context.Result);
    }

    [TestMethod]
    public void Should_ContinueAnonymously_When_EndpointAllowsAnonymousAndTokenIsMissing()
    {
        var filter = new AuthorizationFilter();
        var context = CreateContext(allowAnonymous: true);

        filter.OnAuthorization(context);

        Assert.IsNull(context.Result);
        Assert.IsFalse(context.HttpContext.User.Identity!.IsAuthenticated);
    }

    [TestMethod]
    public void Should_ContinueAnonymously_When_EndpointAllowsAnonymousAndTokenIsInvalid()
    {
        var filter = new AuthorizationFilter();
        var context = CreateContext("Bearer not-a-jwt", allowAnonymous: true);

        filter.OnAuthorization(context);

        Assert.IsNull(context.Result);
        Assert.IsFalse(context.HttpContext.User.Identity!.IsAuthenticated);
    }

    [TestMethod]
    public void Should_AuthenticateUser_When_EndpointAllowsAnonymousAndTokenIsValid()
    {
        var token = new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), Role.Player);
        var filter = new AuthorizationFilter();
        var context = CreateContext($"Bearer {token}", allowAnonymous: true);

        filter.OnAuthorization(context);

        Assert.IsNull(context.Result);
        Assert.IsTrue(context.HttpContext.User.Identity!.IsAuthenticated);
    }

    [TestMethod]
    public void Should_ContinueAnonymously_When_PublicEndpointReceivesFormerRoleToken()
    {
        var token = new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), Role.Organizer);
        var filter = new AuthorizationFilter();
        var context = CreateContext($"Bearer {token}", allowAnonymous: true, currentUser: false);

        filter.OnAuthorization(context);

        Assert.IsNull(context.Result);
        Assert.IsFalse(context.HttpContext.User.Identity!.IsAuthenticated);
    }

    private static AuthorizationFilterContext CreateContext(string? authorizationHeader = null,
        bool allowAnonymous = false, bool currentUser = true)
    {
        var authService = new Mock<IAuthService>();
        authService.Setup(service => service.IsCurrentUser(It.IsAny<Guid>(), It.IsAny<Role>())).Returns(currentUser);
        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection()
                .AddSingleton(TestJwt.ValidationParameters)
                .AddSingleton(authService.Object)
                .BuildServiceProvider(),
        };
        if(authorizationHeader is not null)
        {
            httpContext.Request.Headers.Authorization = authorizationHeader;
        }

        var actionDescriptor = new ActionDescriptor();
        if(allowAnonymous)
        {
            actionDescriptor.EndpointMetadata = [new AllowAnonymousAttribute()];
        }

        var actionContext = new ActionContext(httpContext, new RouteData(), actionDescriptor);
        return new AuthorizationFilterContext(actionContext, []);
    }
}
