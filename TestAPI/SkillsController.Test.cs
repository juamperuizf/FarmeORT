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
        return new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), role);
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(SkillsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_skillService.Object);

        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public async Task Should_ReturnCreatedWithLocation_When_AdministratorPostsValidSkill()
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.CreateSkill(It.IsAny<CreateSkillRequest>()))
            .ReturnsAsync((skill, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PostAsJsonAsync("/api/skills", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.AreEqual($"/api/skills/{skill.Id}", result.Headers.Location?.OriginalString);
        var response = await result.Content.ReadFromJsonAsync<SkillResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(skill.Id, response.Id);
        Assert.AreEqual("SIXSEVEN", response.Code);
        Assert.IsTrue(response.IsActive);
    }

    [TestMethod]
    public async Task Should_ReturnConflict_When_SkillCodeAlreadyExists()
    {
        var notification = new Notification();
        notification.AddError("Code is already registered.", NotificationErrorKind.Conflict);
        _skillService.Setup(s => s.CreateSkill(It.IsAny<CreateSkillRequest>()))
            .ReturnsAsync(((Skill?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PostAsJsonAsync("/api/skills", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Code is already registered." }, response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public async Task Should_ReturnForbidden_When_NonAdministratorPostsSkill_AndNotCallService(Role role)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = await client.PostAsJsonAsync("/api/skills", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _skillService.Verify(s => s.CreateSkill(It.IsAny<CreateSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_PostingSkillWithoutToken_AndNotCallService()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.PostAsJsonAsync("/api/skills", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _skillService.Verify(s => s.CreateSkill(It.IsAny<CreateSkillRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public async Task Should_ReturnOkWithSkills_When_AuthenticatedUserGetsSkills(Role role)
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.GetSkills(It.IsAny<GetSkillsQuery>()))
            .ReturnsAsync([skill]);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = await client.GetAsync("/api/skills");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<List<SkillResponse>>();
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(skill.Id, response[0].Id);
        Assert.AreEqual("SIXSEVEN", response[0].Code);
    }

    [TestMethod]
    public async Task Should_ReturnOkWithSkill_When_SkillExists()
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.GetSkill(skill.Id)).ReturnsAsync((skill, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var result = await client.GetAsync($"/api/skills/{skill.Id}");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<SkillResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(skill.Id, response.Id);
        Assert.AreEqual("SIXSEVEN", response.Code);
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundWithError_When_SkillDoesNotExist()
    {
        var id = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Skill was not found.", NotificationErrorKind.NotFound);
        _skillService.Setup(s => s.GetSkill(id)).ReturnsAsync(((Skill?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var result = await client.GetAsync($"/api/skills/{id}");

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Skill was not found." }, response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow("/api/skills")]
    [DataRow("/api/skills/3f2b8c1e-5d4a-4c7e-9b1a-2f6d8e0a7c11")]
    public async Task Should_ReturnUnauthorized_When_GettingSkillsWithoutToken_AndNotCallService(string route)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync(route);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _skillService.Verify(s => s.GetSkills(It.IsAny<GetSkillsQuery>()), Times.Never);
        _skillService.Verify(s => s.GetSkill(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_PassQueryFiltersToService_When_GettingSkillsWithQueryString()
    {
        _skillService.Setup(s => s.GetSkills(It.IsAny<GetSkillsQuery>())).ReturnsAsync([]);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var result = await client.GetAsync("/api/skills?name=six&category=Meme&difficulty=3&isActive=true");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _skillService.Verify(s => s.GetSkills(It.Is<GetSkillsQuery>(q =>
            q.Name == "six" && q.Category == "Meme" && q.Difficulty == 3 && q.IsActive == true)), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_SkillIdIsNotAGuid()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var result = await client.GetAsync("/api/skills/not-a-guid");

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        _skillService.Verify(s => s.GetSkill(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow("difficulty=abc")]
    [DataRow("isActive=maybe")]
    public async Task Should_ReturnBadRequest_When_QueryFilterHasInvalidValue_AndNotCallService(string query)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var result = await client.GetAsync($"/api/skills?{query}");

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _skillService.Verify(s => s.GetSkills(It.IsAny<GetSkillsQuery>()), Times.Never);
    }

    private static UpdateSkillRequest ValidUpdateRequest(bool isActive = true)
    {
        return new UpdateSkillRequest("Six-Seven 2", "Descripcion actualizada de la skill", "Dance", 4, isActive);
    }

    [TestMethod]
    public async Task Should_ReturnOkWithUpdatedSkill_When_AdministratorPutsValidSkill()
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.UpdateSkill(skill.Id, It.IsAny<UpdateSkillRequest>()))
            .ReturnsAsync((skill, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/skills/{skill.Id}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<SkillResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(skill.Id, response.Id);
        Assert.AreEqual("SIXSEVEN", response.Code);
    }

    [TestMethod]
    public async Task Should_PassRequestToService_When_AdministratorPutsSkill()
    {
        var skill = CreateSkill();
        _skillService.Setup(s => s.UpdateSkill(skill.Id, It.IsAny<UpdateSkillRequest>()))
            .ReturnsAsync((skill, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/skills/{skill.Id}", ValidUpdateRequest(false));

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _skillService.Verify(s => s.UpdateSkill(skill.Id, It.Is<UpdateSkillRequest>(r =>
            r.Name == "Six-Seven 2"
            && r.Description == "Descripcion actualizada de la skill"
            && r.Category == "Dance"
            && r.Difficulty == 4
            && !r.IsActive)), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnBadRequest_When_SkillServiceReturnsNotificationOnUpdate()
    {
        var notification = new Notification();
        notification.AddError("Difficulty needs to be between 1 and 5.");
        _skillService.Setup(s => s.UpdateSkill(It.IsAny<Guid>(), It.IsAny<UpdateSkillRequest>()))
            .ReturnsAsync(((Skill?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/skills/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Difficulty needs to be between 1 and 5." }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundWithError_When_SkillToUpdateDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("Skill was not found.", NotificationErrorKind.NotFound);
        _skillService.Setup(s => s.UpdateSkill(It.IsAny<Guid>(), It.IsAny<UpdateSkillRequest>()))
            .ReturnsAsync(((Skill?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/skills/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Skill was not found." }, response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public async Task Should_ReturnForbidden_When_NonAdministratorPutsSkill_AndNotCallService(Role role)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = await client.PutAsJsonAsync($"/api/skills/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _skillService.Verify(s => s.UpdateSkill(It.IsAny<Guid>(), It.IsAny<UpdateSkillRequest>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_PuttingSkillWithoutToken_AndNotCallService()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.PutAsJsonAsync($"/api/skills/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _skillService.Verify(s => s.UpdateSkill(It.IsAny<Guid>(), It.IsAny<UpdateSkillRequest>()), Times.Never);
    }
}
