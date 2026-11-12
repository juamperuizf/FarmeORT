using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_playerSkillService.Object);

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static HttpClient CreateAuthenticatedClient(WebApplication app, Guid userId, Role role = Role.Player)
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(userId, role));
        return client;
    }

    [TestMethod]
    public void Should_ReturnCreatedWithLocation_When_PlayerDeclaresActiveSkill()
    {
        var declaration = CreateDeclaration();
        _playerSkillService.Setup(s => s.DeclareSkill(declaration.Player.Id, It.IsAny<PlayerSkillRequest>()))
            .Returns((declaration, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, declaration.Player.Id);

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/me/skills")
        {
            Content = JsonContent.Create(new PlayerSkillRequest(declaration.Skill.Id, 4))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.AreEqual($"/api/me/skills/{declaration.Skill.Id}", result.Headers.Location?.OriginalString);
        var response = JsonSerializer.Deserialize<PlayerSkillResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(declaration.Skill.Id, response.SkillId);
        Assert.AreEqual("SIXSEVEN", response.SkillCode);
        Assert.AreEqual("Six-Seven", response.SkillName);
        Assert.AreEqual(4, response.MasteryLevel);
        Assert.AreEqual(new DateOnly(2026, 9, 29), response.DeclaredAt);
    }

    [TestMethod]
    public void Should_ReturnOwnDeclaredSkills_When_PlayerGetsRepertoire()
    {
        var declaration = CreateDeclaration();
        _playerSkillService.Setup(s => s.GetSkills(declaration.Player.Id))
            .Returns([declaration]);
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, declaration.Player.Id);

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/me/skills");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<PlayerSkillResponse>>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(declaration.Skill.Id, response[0].SkillId);
        Assert.AreEqual(4, response[0].MasteryLevel);
        _playerSkillService.Verify(s => s.GetSkills(declaration.Player.Id), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_AccessingRepertoireWithoutToken()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, "/api/me/skills");
        using var getResult = client.Send(getRequest);
        using var postRequest = new HttpRequestMessage(HttpMethod.Post, "/api/me/skills")
        {
            Content = JsonContent.Create(new PlayerSkillRequest(Guid.NewGuid(), 4))
        };
        using var postResult = client.Send(postRequest);
        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/me/skills/{Guid.NewGuid()}");
        using var deleteResult = client.Send(deleteRequest);

        Assert.AreEqual(HttpStatusCode.Unauthorized, getResult.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, postResult.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, deleteResult.StatusCode);
        _playerSkillService.Verify(s => s.GetSkills(It.IsAny<Guid>()), Times.Never);
        _playerSkillService.Verify(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()), Times.Never);
        _playerSkillService.Verify(s => s.RemoveSkill(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbidden_When_NonPlayerAccessesRepertoire(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid(), role);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, "/api/me/skills");
        using var getResult = client.Send(getRequest);
        using var postRequest = new HttpRequestMessage(HttpMethod.Post, "/api/me/skills")
        {
            Content = JsonContent.Create(new PlayerSkillRequest(Guid.NewGuid(), 4))
        };
        using var postResult = client.Send(postRequest);
        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/me/skills/{Guid.NewGuid()}");
        using var deleteResult = client.Send(deleteRequest);

        Assert.AreEqual(HttpStatusCode.Forbidden, getResult.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, postResult.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, deleteResult.StatusCode);
        _playerSkillService.Verify(s => s.GetSkills(It.IsAny<Guid>()), Times.Never);
        _playerSkillService.Verify(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()), Times.Never);
        _playerSkillService.Verify(s => s.RemoveSkill(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnBadRequest_When_MasteryLevelIsInvalid()
    {
        var notification = new Notification();
        notification.AddError("El nivel de dominio debe estar entre 1 y 5.");
        _playerSkillService.Setup(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()))
            .Returns(((PlayerSkill?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/me/skills")
        {
            Content = JsonContent.Create(new PlayerSkillRequest(Guid.NewGuid(), 0))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "El nivel de dominio debe estar entre 1 y 5." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_DeclaringMissingSkill()
    {
        var notification = new Notification();
        notification.AddError("No se encontró la skill.", NotificationErrorKind.NotFound);
        _playerSkillService.Setup(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()))
            .Returns(((PlayerSkill?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/me/skills")
        {
            Content = JsonContent.Create(new PlayerSkillRequest(Guid.NewGuid(), 4))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró la skill." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnConflict_When_SkillIsAlreadyDeclared()
    {
        var notification = new Notification();
        notification.AddError("La skill ya está declarada.", NotificationErrorKind.Conflict);
        _playerSkillService.Setup(s => s.DeclareSkill(It.IsAny<Guid>(), It.IsAny<PlayerSkillRequest>()))
            .Returns(((PlayerSkill?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/me/skills")
        {
            Content = JsonContent.Create(new PlayerSkillRequest(Guid.NewGuid(), 4))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "La skill ya está declarada." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnEmptyList_When_PlayerHasNoDeclaredSkills()
    {
        _playerSkillService.Setup(s => s.GetSkills(It.IsAny<Guid>())).Returns([]);
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/me/skills");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<PlayerSkillResponse>>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.IsEmpty(response);
    }

    [TestMethod]
    public void Should_ReturnNoContent_When_PlayerRemovesDeclaredSkill()
    {
        var playerId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        _playerSkillService.Setup(s => s.RemoveSkill(playerId, skillId)).Returns(new Notification());
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, playerId);

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/me/skills/{skillId}");
        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
        Assert.AreEqual(0L, result.Content.Headers.ContentLength);
        _playerSkillService.Verify(s => s.RemoveSkill(playerId, skillId), Times.Once);
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedError_When_DeclaredSkillCannotBeRemoved(NotificationErrorKind errorKind,
        HttpStatusCode expectedStatus)
    {
        var playerId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Declared skill cannot be removed.", errorKind);
        _playerSkillService.Setup(s => s.RemoveSkill(playerId, skillId)).Returns(notification);
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, playerId);

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/me/skills/{skillId}");
        using var result = client.Send(request);

        Assert.AreEqual(expectedStatus, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Declared skill cannot be removed." }, response.Errors.ToArray());
        _playerSkillService.Verify(s => s.RemoveSkill(playerId, skillId), Times.Once);
    }
}
