using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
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
        return new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(userId, role);
    }

    private static string TokenWithUserId(string? userId)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, nameof(Role.Organizer)) };
        if(userId is not null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwt.SigningKey)), SecurityAlgorithms.HmacSha256);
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
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_requiredSkillService.Object);

        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public async Task Should_IncludeBearerChallenge_When_RequiredSkillTokenIsMissing()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}/required-skills",
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        Assert.AreEqual("Bearer", result.Headers.WwwAuthenticate.SingleOrDefault()?.Scheme);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("not-a-guid")]
    [DataRow("00000000-0000-0000-0000-000000000000")]
    public async Task Should_ReturnUnauthorized_When_RequiredSkillTokenHasInvalidUserId(string? userId)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenWithUserId(userId));

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}/required-skills",
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _requiredSkillService.Verify(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow("bearer")]
    [DataRow("BEARER")]
    public async Task Should_AcceptBearerSchemeRegardlessOfCase_When_PostingRequiredSkill(string scheme)
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        _requiredSkillService.Setup(s => s.AddRequiredSkill(organizerId, tournamentId, It.IsAny<RequiredSkillRequest>()))
            .ReturnsAsync(([], new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(scheme,
            TokenFor(organizerId, Role.Organizer));

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{tournamentId}/required-skills",
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _requiredSkillService.Verify(s => s.AddRequiredSkill(organizerId, tournamentId,
            It.IsAny<RequiredSkillRequest>()), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnOkWithRequiredSkills_When_OrganizerPostsRequiredSkill()
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var skill = CreateSkill();
        _requiredSkillService.Setup(s => s.AddRequiredSkill(organizerId, tournamentId, It.IsAny<RequiredSkillRequest>()))
            .ReturnsAsync(([skill], new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(organizerId, Role.Organizer));

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{tournamentId}/required-skills",
            new RequiredSkillRequest(skill.Id));

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<List<SkillResponse>>();
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(skill.Id, response[0].Id);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public async Task Should_ReturnForbidden_When_NonOrganizerPostsRequiredSkill_AndNotCallService(Role role)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), role));

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}/required-skills",
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _requiredSkillService.Verify(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_PostingRequiredSkillWithoutToken_AndNotCallService()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}/required-skills",
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _requiredSkillService.Verify(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnForbiddenWithError_When_OrganizerDoesNotOwnTournament()
    {
        var notification = new Notification();
        notification.AddError("Only the tournament organizer can manage its required skills.",
            NotificationErrorKind.Forbidden);
        _requiredSkillService.Setup(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>())).ReturnsAsync(((IReadOnlyList<Skill>?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), Role.Organizer));

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}/required-skills",
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Only the tournament organizer can manage its required skills." },
            response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public async Task Should_TranslateNotificationKindToStatus_When_PostingRequiredSkillFails(
        NotificationErrorKind kind, HttpStatusCode expected)
    {
        var notification = new Notification();
        notification.AddError("Something failed.", kind);
        _requiredSkillService.Setup(s => s.AddRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<RequiredSkillRequest>())).ReturnsAsync(((IReadOnlyList<Skill>?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), Role.Organizer));

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}/required-skills",
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.AreEqual(expected, result.StatusCode);
    }

    [TestMethod]
    public async Task Should_ReturnNoContent_When_OrganizerDeletesRequiredSkill()
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        _requiredSkillService.Setup(s => s.RemoveRequiredSkill(organizerId, tournamentId, skillId))
            .ReturnsAsync(new Notification());
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(organizerId, Role.Organizer));

        using var result = await client.DeleteAsync($"/api/tournaments/{tournamentId}/required-skills/{skillId}");

        Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public async Task Should_ReturnForbidden_When_NonOrganizerDeletesRequiredSkill_AndNotCallService(Role role)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), role));

        using var result = await client.DeleteAsync(
            $"/api/tournaments/{Guid.NewGuid()}/required-skills/{Guid.NewGuid()}");

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _requiredSkillService.Verify(s => s.RemoveRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_DeletingRequiredSkillWithoutToken_AndNotCallService()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.DeleteAsync(
            $"/api/tournaments/{Guid.NewGuid()}/required-skills/{Guid.NewGuid()}");

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _requiredSkillService.Verify(s => s.RemoveRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public async Task Should_TranslateNotificationKindToStatus_When_DeletingRequiredSkillFails(
        NotificationErrorKind kind, HttpStatusCode expected)
    {
        var notification = new Notification();
        notification.AddError("Something failed.", kind);
        _requiredSkillService.Setup(s => s.RemoveRequiredSkill(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ReturnsAsync(notification);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), Role.Organizer));

        using var result = await client.DeleteAsync(
            $"/api/tournaments/{Guid.NewGuid()}/required-skills/{Guid.NewGuid()}");

        Assert.AreEqual(expected, result.StatusCode);
    }

    [TestMethod]
    public async Task Should_ReturnOkWithRequiredSkills_When_AnonymousGetsRequiredSkills()
    {
        var tournamentId = Guid.NewGuid();
        var skill = CreateSkill();
        _requiredSkillService.Setup(s => s.GetRequiredSkills(tournamentId, false))
            .ReturnsAsync(([skill], new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync($"/api/tournaments/{tournamentId}/required-skills");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<List<SkillResponse>>();
        Assert.IsNotNull(response);
        Assert.AreEqual(skill.Id, response.Single().Id);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public async Task Should_PassIsAuthenticatedTrue_When_TokenIsPresentOnGetRequiredSkills(Role role)
    {
        _requiredSkillService.Setup(s => s.GetRequiredSkills(It.IsAny<Guid>(), It.IsAny<bool>()))
            .ReturnsAsync(([], new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(Guid.NewGuid(), role));

        using var result = await client.GetAsync($"/api/tournaments/{Guid.NewGuid()}/required-skills");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _requiredSkillService.Verify(s => s.GetRequiredSkills(It.IsAny<Guid>(), true), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundWithError_When_TournamentOfRequiredSkillsDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
        _requiredSkillService.Setup(s => s.GetRequiredSkills(It.IsAny<Guid>(), It.IsAny<bool>()))
            .ReturnsAsync(((IReadOnlyList<Skill>?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync($"/api/tournaments/{Guid.NewGuid()}/required-skills");

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Tournament was not found." }, response.Errors.ToArray());
    }
}
