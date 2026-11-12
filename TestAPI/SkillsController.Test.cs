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
public class SkillsControllerTests
{
    private readonly Mock<ISkillService> _skillService = new();

    private static CreateSkillRequest ValidRequest()
    {
        return new CreateSkillRequest("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
    }

    private static Skill CreateSkill()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    private static string TokenFor(Role role)
    {
        return new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), role);
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(SkillsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_skillService.Object);

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnCreatedWithLocation_When_AdministratorPostsValidSkill()
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.CreateSkill(It.IsAny<Guid>(), It.IsAny<CreateSkillRequest>()))
            .Returns((skill, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/skills")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.AreEqual($"/api/skills/{skill.Id}", result.Headers.Location?.OriginalString);
        var response = JsonSerializer.Deserialize<SkillResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(skill.Id, response.Id);
        Assert.AreEqual("SIXSEVEN", response.Code);
        Assert.IsTrue(response.IsActive);
    }

    [TestMethod]
    public void Should_ReturnConflict_When_SkillCodeAlreadyExists()
    {
        var notification = new Notification();
        notification.AddError("El código ya está registrado.", NotificationErrorKind.Conflict);
        _skillService.Setup(s => s.CreateSkill(It.IsAny<Guid>(), It.IsAny<CreateSkillRequest>()))
            .Returns(((Skill?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/skills")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "El código ya está registrado." }, response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbidden_When_NonAdministratorPostsSkill_AndNotCallService(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/skills")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _skillService.Verify(s => s.CreateSkill(It.IsAny<Guid>(), It.IsAny<CreateSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_PostingSkillWithoutToken_AndNotCallService()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/skills")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _skillService.Verify(s => s.CreateSkill(It.IsAny<Guid>(), It.IsAny<CreateSkillRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnOkWithSkills_When_AuthenticatedUserGetsSkills(Role role)
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.GetSkills(It.IsAny<GetSkillsQuery>()))
            .Returns([skill]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/skills");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<SkillResponse>>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(skill.Id, response[0].Id);
        Assert.AreEqual("SIXSEVEN", response[0].Code);
    }

    [TestMethod]
    public void Should_ReturnOkWithSkill_When_SkillExists()
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.GetSkill(skill.Id)).Returns((skill, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/skills/{skill.Id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<SkillResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(skill.Id, response.Id);
        Assert.AreEqual("SIXSEVEN", response.Code);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_SkillDoesNotExist()
    {
        var id = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("No se encontró la skill.", NotificationErrorKind.NotFound);
        _skillService.Setup(s => s.GetSkill(id)).Returns(((Skill?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/skills/{id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró la skill." }, response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow("/api/skills")]
    [DataRow("/api/skills/3f2b8c1e-5d4a-4c7e-9b1a-2f6d8e0a7c11")]
    public void Should_ReturnUnauthorized_When_GettingSkillsWithoutToken_AndNotCallService(string route)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, route);
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _skillService.Verify(s => s.GetSkills(It.IsAny<GetSkillsQuery>()), Times.Never);
        _skillService.Verify(s => s.GetSkill(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_PassQueryFiltersToService_When_GettingSkillsWithQueryString()
    {
        _skillService.Setup(s => s.GetSkills(It.IsAny<GetSkillsQuery>())).Returns([]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/skills?name=six&category=Meme&difficulty=3&isActive=true");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _skillService.Verify(s => s.GetSkills(It.Is<GetSkillsQuery>(q =>
            q.Name == "six" && q.Category == "Meme" && q.Difficulty == 3 && q.IsActive == true)), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_SkillIdIsNotAGuid()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/skills/not-a-guid");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        _skillService.Verify(s => s.GetSkill(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow("difficulty=abc")]
    [DataRow("isActive=maybe")]
    public void Should_ReturnBadRequest_When_QueryFilterHasInvalidValue_AndNotCallService(string query)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/skills?{query}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _skillService.Verify(s => s.GetSkills(It.IsAny<GetSkillsQuery>()), Times.Never);
    }

    private static UpdateSkillRequest ValidUpdateRequest(bool isActive = true)
    {
        return new UpdateSkillRequest("Six-Seven 2", "Descripcion actualizada de la skill", "Dance", 4, isActive);
    }

    [TestMethod]
    public void Should_ReturnOkWithUpdatedSkill_When_AdministratorPutsValidSkill()
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.UpdateSkill(It.IsAny<Guid>(), skill.Id, It.IsAny<UpdateSkillRequest>()))
            .Returns((skill, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/skills/{skill.Id}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<SkillResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(skill.Id, response.Id);
        Assert.AreEqual("SIXSEVEN", response.Code);
    }

    [TestMethod]
    public void Should_PassRequestToService_When_AdministratorPutsSkill()
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.UpdateSkill(It.IsAny<Guid>(), skill.Id, It.IsAny<UpdateSkillRequest>()))
            .Returns((skill, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/skills/{skill.Id}")
        {
            Content = JsonContent.Create(ValidUpdateRequest(false))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _skillService.Verify(s => s.UpdateSkill(It.IsAny<Guid>(), skill.Id, It.Is<UpdateSkillRequest>(r =>
            r.Name == "Six-Seven 2"
            && r.Description == "Descripcion actualizada de la skill"
            && r.Category == "Dance"
            && r.Difficulty == 4
            && !r.IsActive)), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnBadRequest_When_SkillServiceReturnsNotificationOnUpdate()
    {
        var notification = new Notification();
        notification.AddError("La dificultad debe estar entre 1 y 5.");
        _skillService.Setup(s => s.UpdateSkill(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateSkillRequest>()))
            .Returns(((Skill?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/skills/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "La dificultad debe estar entre 1 y 5." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_SkillToUpdateDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("No se encontró la skill.", NotificationErrorKind.NotFound);
        _skillService.Setup(s => s.UpdateSkill(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateSkillRequest>()))
            .Returns(((Skill?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/skills/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró la skill." }, response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbidden_When_NonAdministratorPutsSkill_AndNotCallService(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/skills/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _skillService.Verify(s => s.UpdateSkill(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_PuttingSkillWithoutToken_AndNotCallService()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/skills/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _skillService.Verify(s => s.UpdateSkill(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_PassAdministratorAsActor_When_AdministratorCreatesSkill()
    {
        var administratorId = Guid.NewGuid();
        var skill = CreateSkill();
        _skillService.Setup(s => s.CreateSkill(administratorId, It.IsAny<CreateSkillRequest>()))
            .Returns((skill, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(administratorId, Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/skills", ValidRequest()).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        _skillService.Verify(s => s.CreateSkill(administratorId, It.IsAny<CreateSkillRequest>()), Times.Once);
    }

    [TestMethod]
    public void Should_PassAdministratorAsActor_When_AdministratorUpdatesSkill()
    {
        var administratorId = Guid.NewGuid();
        var skill = CreateSkill();
        _skillService.Setup(s => s.UpdateSkill(administratorId, skill.Id, It.IsAny<UpdateSkillRequest>()))
            .Returns((skill, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(administratorId, Role.Administrator));
        var body = new
        {
            name = "Six-Seven",
            description = "Skill de ejemplo con descripcion suficiente",
            category = "Meme",
            difficulty = 3,
            isActive = true
        };

        using var result = client.PutAsJsonAsync($"/api/skills/{skill.Id}", body).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _skillService.Verify(s => s.UpdateSkill(administratorId, skill.Id, It.IsAny<UpdateSkillRequest>()), Times.Once);
    }
}
