using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Models;
using Moq;
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class PlayerSkillsControllerTests
{
    private readonly Mock<IPlayerSkillService> _playerSkillService = new();

    private static PlayerSkill CreateDeclaration()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        Assert.IsNotNull(declaration);
        return declaration;
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(PlayerSkillsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_playerSkillService.Object);

        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static HttpClient CreateAuthenticatedClient(WebApplication app, Guid userId, Role role = Role.Player)
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(userId, role));
        return client;
    }

    [TestMethod]
    public async Task Should_ReturnCreatedWithLocation_When_PlayerDeclaresActiveSkill()
    {
        var declaration = CreateDeclaration();
        _playerSkillService.Setup(s => s.DeclareSkill(declaration.Player.Id, It.IsAny<PlayerSkillRequest>()))
            .ReturnsAsync((declaration, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = CreateAuthenticatedClient(app, declaration.Player.Id);

        using var result = await client.PostAsJsonAsync("/api/me/skills", new PlayerSkillRequest(declaration.Skill.Id, 4));

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.AreEqual($"/api/me/skills/{declaration.Skill.Id}", result.Headers.Location?.OriginalString);
        var response = await result.Content.ReadFromJsonAsync<PlayerSkillResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(declaration.Skill.Id, response.SkillId);
        Assert.AreEqual("SIXSEVEN", response.SkillCode);
        Assert.AreEqual("Six-Seven", response.SkillName);
        Assert.AreEqual(4, response.MasteryLevel);
        Assert.AreEqual(new DateOnly(2026, 9, 29), response.DeclaredAt);
    }

    [TestMethod]
    public async Task Should_ReturnOwnDeclaredSkills_When_PlayerGetsRepertoire()
    {
        var declaration = CreateDeclaration();
        _playerSkillService.Setup(s => s.GetSkills(declaration.Player.Id))
            .ReturnsAsync([declaration]);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = CreateAuthenticatedClient(app, declaration.Player.Id);

        using var result = await client.GetAsync("/api/me/skills");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<List<PlayerSkillResponse>>();
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(declaration.Skill.Id, response[0].SkillId);
        Assert.AreEqual(4, response[0].MasteryLevel);
        _playerSkillService.Verify(s => s.GetSkills(declaration.Player.Id), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_AccessingRepertoireWithoutToken()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var getResult = await client.GetAsync("/api/me/skills");
        using var postResult = await client.PostAsJsonAsync("/api/me/skills", new PlayerSkillRequest(Guid.NewGuid(), 4));

        Assert.AreEqual(HttpStatusCode.Unauthorized, getResult.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, postResult.StatusCode);
        _playerSkillService.Verify(s => s.GetSkills(It.IsAny<Guid>()), Times.Never);
        _playerSkillService.Verify(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public async Task Should_ReturnForbidden_When_NonPlayerAccessesRepertoire(Role role)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid(), role);

        using var getResult = await client.GetAsync("/api/me/skills");
        using var postResult = await client.PostAsJsonAsync("/api/me/skills", new PlayerSkillRequest(Guid.NewGuid(), 4));

        Assert.AreEqual(HttpStatusCode.Forbidden, getResult.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, postResult.StatusCode);
        _playerSkillService.Verify(s => s.GetSkills(It.IsAny<Guid>()), Times.Never);
        _playerSkillService.Verify(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnBadRequest_When_MasteryLevelIsInvalid()
    {
        var notification = new Notification();
        notification.AddError("Mastery level needs to be between 1 and 5.");
        _playerSkillService.Setup(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()))
            .ReturnsAsync(((PlayerSkill?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());

        using var result = await client.PostAsJsonAsync("/api/me/skills", new PlayerSkillRequest(Guid.NewGuid(), 0));

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Mastery level needs to be between 1 and 5." }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_DeclaringMissingSkill()
    {
        var notification = new Notification();
        notification.AddError("Skill was not found.", NotificationErrorKind.NotFound);
        _playerSkillService.Setup(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()))
            .ReturnsAsync(((PlayerSkill?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());

        using var result = await client.PostAsJsonAsync("/api/me/skills", new PlayerSkillRequest(Guid.NewGuid(), 4));

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Skill was not found." }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnConflict_When_SkillIsAlreadyDeclared()
    {
        var notification = new Notification();
        notification.AddError("Skill is already declared.", NotificationErrorKind.Conflict);
        _playerSkillService.Setup(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()))
            .ReturnsAsync(((PlayerSkill?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());

        using var result = await client.PostAsJsonAsync("/api/me/skills", new PlayerSkillRequest(Guid.NewGuid(), 4));

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Skill is already declared." }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnEmptyList_When_PlayerHasNoDeclaredSkills()
    {
        _playerSkillService.Setup(s => s.GetSkills(It.IsAny<Guid>())).ReturnsAsync([]);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());

        using var result = await client.GetAsync("/api/me/skills");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<List<PlayerSkillResponse>>();
        Assert.IsNotNull(response);
        Assert.IsEmpty(response);
    }
}
