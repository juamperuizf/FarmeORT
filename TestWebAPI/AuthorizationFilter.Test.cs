using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using DataAccess.Security;
using Domain.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Moq;
using WebApi;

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
    [TypeFilter(typeof(AuthorizeFilter), Arguments = new object[] { AuthorizationConfiguration.OrganizerOnly })]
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
    public async Task Should_ReturnUnauthorized_WithoutToken_AndNotExecuteProtectedAction()
    {
        var probe = new Mock<IAuthorizationProbe>();
        await using var app = CreateApplication(probe.Object);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var response = await client.GetAsync("/test/authorization/protected");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_BeforeValidatingProtectedRequestBody()
    {
        var probe = new Mock<IAuthorizationProbe>();
        await using var app = CreateApplication(probe.Object);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var response = await client.PostAsync("/test/authorization/protected", null);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public async Task Should_ReturnForbidden_ForWrongRole_AndNotExecuteProtectedAction(Role role)
    {
        var probe = new Mock<IAuthorizationProbe>();
        await using var app = CreateApplication(probe.Object);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), role));

        using var response = await client.GetAsync("/test/authorization/organizer");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    public async Task Should_AllowOrganizerToken_ThroughRolePolicy()
    {
        var probe = new Mock<IAuthorizationProbe>();
        await using var app = CreateApplication(probe.Object);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), Role.Organizer));

        using var response = await client.GetAsync("/test/authorization/organizer");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_TokenSignatureIsInvalid()
    {
        var probe = new Mock<IAuthorizationProbe>();
        await using var app = CreateApplication(probe.Object);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator("a-different-test-signing-key-over-32-bytes")
                .GenerateToken(Guid.NewGuid(), Role.Organizer));

        using var response = await client.GetAsync("/test/authorization/organizer");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_TokenHasExpired()
    {
        var probe = new Mock<IAuthorizationProbe>();
        await using var app = CreateApplication(probe.Object);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwt.SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: [new Claim(ClaimTypes.Role, nameof(Role.Organizer))],
            notBefore: DateTime.UtcNow.AddMinutes(-2),
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: credentials);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtSecurityTokenHandler().WriteToken(token));

        using var response = await client.GetAsync("/test/authorization/organizer");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        probe.Verify(p => p.Execute(), Times.Never);
    }

    private static WebApplication CreateApplication(IAuthorizationProbe probe)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(AuthorizationProbeController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(probe);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }
}
