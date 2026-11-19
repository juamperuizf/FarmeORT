using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using BusinessLogic;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using IDataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Moq;
using WebApi;
using WebApi.Filters;

namespace TestAPI;

public interface IAuthorizationProbe
{
    void Execute();
}

[ApiController]
[Route("test/authorization")]
public class AuthorizationProbeController(IAuthorizationProbe probe) : ControllerBase
{
    [HttpGet("protected")]
    public IActionResult Protected()
    {
        probe.Execute();
        return Ok();
    }

    [HttpPost("protected")]
    public IActionResult ProtectedWithBody([FromBody] string value)
    {
        probe.Execute();
        return Ok(value);
    }

    [HttpGet("organizer")]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult Organizer()
    {
        probe.Execute();
        return Ok();
    }
}

[TestClass]
public class AuthorizationFilterTests
{
    [TestMethod]
    public void Should_ReturnUnauthorized_WithoutToken_AndNotExecuteProtectedAction()
    {
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var request = new HttpRequestMessage(HttpMethod.Get, "/test/authorization/protected");
        using var response = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_BeforeValidatingProtectedRequestBody()
    {
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var request = new HttpRequestMessage(HttpMethod.Post, "/test/authorization/protected");
        using var response = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbidden_ForWrongRole_AndNotExecuteProtectedAction(Role role)
    {
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), role));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/test/authorization/organizer");
        using var response = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    public void Should_AllowOrganizerToken_ThroughRoleFilter()
    {
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), Role.Organizer));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/test/authorization/organizer");
        using var response = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenUserIsNoLongerActive()
    {
        var userId = Guid.NewGuid();
        var userRepository = new Mock<IUserRepository>();
        var authService = new AuthService(userRepository.Object, new Mock<IPasswordHasher>().Object,
            new Mock<ITokenGenerator>().Object);
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object, authService);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(userId, Role.Organizer));

        using var response = client.GetAsync("/test/authorization/organizer").Result;

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenRoleNoLongerMatchesUser()
    {
        var (user, notification) = User.Create("Ana", "Perez", "ana@example.test", "ana",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Player);
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(user);
        var userRepository = new Mock<IUserRepository>();
        userRepository.Setup(repository => repository.GetById(user.Id)).Returns(user);
        var authService = new AuthService(userRepository.Object, new Mock<IPasswordHasher>().Object,
            new Mock<ITokenGenerator>().Object);
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object, authService);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(user.Id, Role.Organizer));

        using var response = client.GetAsync("/test/authorization/organizer").Result;

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    public void Should_AllowToken_When_UserIsActiveAndRoleIsCurrent()
    {
        var (user, notification) = User.Create("Ana", "Perez", "ana@example.test", "ana",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(user);
        var userRepository = new Mock<IUserRepository>();
        userRepository.Setup(repository => repository.GetById(user.Id)).Returns(user);
        var authService = new AuthService(userRepository.Object, new Mock<IPasswordHasher>().Object,
            new Mock<ITokenGenerator>().Object);
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object, authService);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(user.Id, Role.Organizer));

        using var response = client.GetAsync("/test/authorization/organizer").Result;

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenSignatureIsInvalid()
    {
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator("a-different-test-signing-key-over-32-bytes")
                .GenerateToken(Guid.NewGuid(), Role.Organizer));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/test/authorization/organizer");
        using var response = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenHasExpired()
    {
        var probe = new Mock<IAuthorizationProbe>();
        using var app = CreateApplication(probe.Object);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtTestHelper.SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: [new Claim(ClaimTypes.Role, nameof(Role.Organizer))],
            notBefore: DateTime.UtcNow.AddMinutes(-2),
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: credentials);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtSecurityTokenHandler().WriteToken(token));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/test/authorization/organizer");
        using var response = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    private static WebApplication CreateApplication(IAuthorizationProbe probe, IAuthService? authService = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(AuthorizationProbeController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(probe);
        if(authService is not null)
        {
            builder.Services.AddSingleton(authService);
        }
        else
        {
            JwtTestHelper.AllowCurrentUsers(builder.Services);
        }

        var app = builder.Build();
        app.MapControllers();
        return app;
    }
}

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
        var token = new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(userId, Role.Organizer);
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
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtTestHelper.SigningKey)), SecurityAlgorithms.HmacSha256);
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
        var token = new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), tokenRole);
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
        var token = new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), tokenRole);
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
        var token = new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), Role.Player);
        var filter = new AuthorizationFilter();
        var context = CreateContext($"Bearer {token}", allowAnonymous: true);

        filter.OnAuthorization(context);

        Assert.IsNull(context.Result);
        Assert.IsTrue(context.HttpContext.User.Identity!.IsAuthenticated);
    }

    [TestMethod]
    public void Should_ContinueAnonymously_When_PublicEndpointReceivesFormerRoleToken()
    {
        var token = new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), Role.Organizer);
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
                .AddSingleton(JwtTestHelper.ValidationParameters)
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
