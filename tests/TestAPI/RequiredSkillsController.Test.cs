using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Models;
using Moq;
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class RequiredSkillsControllerTests
{
    private readonly Mock<IRequiredSkillService> _requiredSkillService = new();

    private static Skill CreateSkill()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    private static string TokenFor(Guid userId, Role role)
    {
        return new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(userId, role);
    }

    private static string TokenWithUserId(string? userId)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, nameof(Role.Organizer)) };
        if(userId is not null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtTestHelper.SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(RequiredSkillsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_requiredSkillService.Object);

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_IncludeBearerChallenge_When_RequiredSkillTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/required-skills")
        {
            Content = JsonContent.Create(new RequiredSkillRequest(Guid.NewGuid()))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        Assert.AreEqual("Bearer", result.Headers.WwwAuthenticate.SingleOrDefault()?.Scheme);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("not-a-guid")]
    [DataRow("00000000-0000-0000-0000-000000000000")]
    public void Should_ReturnUnauthorized_When_RequiredSkillTokenHasInvalidUserId(string? userId)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenWithUserId(userId));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/required-skills")
        {
            Content = JsonContent.Create(new RequiredSkillRequest(Guid.NewGuid()))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _requiredSkillService.Verify(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow("bearer")]
    [DataRow("BEARER")]
    public void Should_AcceptBearerSchemeRegardlessOfCase_When_PostingRequiredSkill(string scheme)
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        _requiredSkillService.Setup(s => s.AddRequiredSkill(organizerId, tournamentId, It.IsAny<RequiredSkillRequest>()))
            .Returns(([], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(scheme,
            TokenFor(organizerId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{tournamentId}/required-skills")
        {
            Content = JsonContent.Create(new RequiredSkillRequest(Guid.NewGuid()))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _requiredSkillService.Verify(s => s.AddRequiredSkill(organizerId, tournamentId,
            It.IsAny<RequiredSkillRequest>()), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnOkWithRequiredSkills_When_OrganizerPostsRequiredSkill()
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var skill = CreateSkill();
        _requiredSkillService.Setup(s => s.AddRequiredSkill(organizerId, tournamentId, It.IsAny<RequiredSkillRequest>()))
            .Returns(([skill], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(organizerId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{tournamentId}/required-skills")
        {
            Content = JsonContent.Create(new RequiredSkillRequest(skill.Id))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<SkillResponse>>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(skill.Id, response[0].Id);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbidden_When_NonOrganizerPostsRequiredSkill_AndNotCallService(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/required-skills")
        {
            Content = JsonContent.Create(new RequiredSkillRequest(Guid.NewGuid()))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _requiredSkillService.Verify(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_PostingRequiredSkillWithoutToken_AndNotCallService()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/required-skills")
        {
            Content = JsonContent.Create(new RequiredSkillRequest(Guid.NewGuid()))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _requiredSkillService.Verify(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnForbiddenWithError_When_OrganizerDoesNotOwnTournament()
    {
        var notification = new Notification();
        notification.AddError("Solo el organizador del torneo puede gestionar sus skills obligatorias.",
            NotificationErrorKind.Forbidden);
        _requiredSkillService.Setup(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>())).Returns(((IReadOnlyList<Skill>?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/required-skills")
        {
            Content = JsonContent.Create(new RequiredSkillRequest(Guid.NewGuid()))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Solo el organizador del torneo puede gestionar sus skills obligatorias." },
            response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_TranslateNotificationKindToStatus_When_PostingRequiredSkillFails(
        NotificationErrorKind kind, HttpStatusCode expected)
    {
        var notification = new Notification();
        notification.AddError("Something failed.", kind);
        _requiredSkillService.Setup(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>())).Returns(((IReadOnlyList<Skill>?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/required-skills")
        {
            Content = JsonContent.Create(new RequiredSkillRequest(Guid.NewGuid()))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(expected, result.StatusCode);
    }

    [TestMethod]
    public void Should_ReturnNoContent_When_OrganizerDeletesRequiredSkill()
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        _requiredSkillService.Setup(s => s.RemoveRequiredSkill(organizerId, tournamentId, skillId))
            .Returns(new Notification());
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(organizerId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/tournaments/{tournamentId}/required-skills/{skillId}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbidden_When_NonOrganizerDeletesRequiredSkill_AndNotCallService(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/tournaments/{Guid.NewGuid()}/required-skills/{Guid.NewGuid()}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _requiredSkillService.Verify(s => s.RemoveRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_DeletingRequiredSkillWithoutToken_AndNotCallService()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/tournaments/{Guid.NewGuid()}/required-skills/{Guid.NewGuid()}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _requiredSkillService.Verify(s => s.RemoveRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_TranslateNotificationKindToStatus_When_DeletingRequiredSkillFails(
        NotificationErrorKind kind, HttpStatusCode expected)
    {
        var notification = new Notification();
        notification.AddError("Something failed.", kind);
        _requiredSkillService.Setup(s => s.RemoveRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>()))
            .Returns(notification);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/tournaments/{Guid.NewGuid()}/required-skills/{Guid.NewGuid()}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(expected, result.StatusCode);
    }

    [TestMethod]
    public void Should_ReturnOkWithRequiredSkills_When_AnonymousGetsRequiredSkills()
    {
        var tournamentId = Guid.NewGuid();
        var skill = CreateSkill();
        _requiredSkillService.Setup(s => s.GetRequiredSkills(tournamentId, false))
            .Returns(([skill], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{tournamentId}/required-skills");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<SkillResponse>>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(skill.Id, response.Single().Id);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_PassIsAuthenticatedTrue_When_TokenIsPresentOnGetRequiredSkills(Role role)
    {
        _requiredSkillService.Setup(s => s.GetRequiredSkills(It.IsAny<Guid>(), It.IsAny<bool>()))
            .Returns(([], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{Guid.NewGuid()}/required-skills");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _requiredSkillService.Verify(s => s.GetRequiredSkills(It.IsAny<Guid>(), true), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_TournamentOfRequiredSkillsDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
        _requiredSkillService.Setup(s => s.GetRequiredSkills(It.IsAny<Guid>(), It.IsAny<bool>()))
            .Returns(((IReadOnlyList<Skill>?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{Guid.NewGuid()}/required-skills");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró el torneo." }, response.Errors.ToArray());
    }
}
