using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Models;
using Moq;
using ServiceFactory;
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class EloRulesControllerTests
{
    private readonly Mock<IEloRuleService> _eloRuleService = new();

    private static EloRule CreateRule()
    {
        var (rule, _) = EloRule.Create("Intensiva", 48);
        Assert.IsNotNull(rule);
        return rule;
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
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(EloRulesController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_eloRuleService.Object);

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static WebApplication CreateComposedApplication(IEloRuleRepository repository)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(EloRulesController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddFarmeOrtServices(
            "Server=localhost;Database=EloRuleTests;Integrated Security=True;TrustServerCertificate=True",
            JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(repository);
        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnCreatedWithLocation_When_AdministratorPostsValidEloRule()
    {
        var rule = CreateRule();
        _eloRuleService.Setup(s => s.CreateEloRule(It.Is<CreateEloRuleRequest>(r => r.Name == "Intensiva"
                && r.KFactor == 48)))
            .Returns((rule, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/elo-rules")
        {
            Content = JsonContent.Create(new CreateEloRuleRequest("Intensiva", 48))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.AreEqual($"/api/elo-rules/{rule.Id}", result.Headers.Location?.OriginalString);
        var response = JsonSerializer.Deserialize<EloRuleResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(rule.Id, response.Id);
        Assert.AreEqual("Intensiva", response.Name);
        Assert.AreEqual(48, response.KFactor);
        _eloRuleService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnEloRules_When_AuthenticatedUserListsThem()
    {
        var rule = CreateRule();
        _eloRuleService.Setup(s => s.GetEloRules()).Returns([rule]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Organizer));

        using var result = client.GetAsync("/api/elo-rules").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<EloRuleResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(rule.Id, response[0].Id);
        Assert.AreEqual("Intensiva", response[0].Name);
        Assert.AreEqual(48, response[0].KFactor);
        _eloRuleService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnEloRule_When_AuthenticatedUserRequestsExistingId()
    {
        var rule = CreateRule();
        _eloRuleService.Setup(s => s.GetEloRule(rule.Id)).Returns((rule, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Player));

        using var result = client.GetAsync($"/api/elo-rules/{rule.Id}").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<EloRuleResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(rule.Id, response.Id);
        Assert.AreEqual(48, response.KFactor);
        _eloRuleService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnUpdatedEloRule_When_AdministratorPutsValidChanges()
    {
        var rule = CreateRule();
        _eloRuleService.Setup(s => s.UpdateEloRule(rule.Id, It.Is<UpdateEloRuleRequest>(r => r.Name == "Intensiva"
                && r.KFactor == 64)))
            .Returns((rule, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.PutAsJsonAsync($"/api/elo-rules/{rule.Id}", new UpdateEloRuleRequest("Intensiva", 64))
            .GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<EloRuleResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(rule.Id, response.Id);
        _eloRuleService.VerifyAll();
    }

    [TestMethod]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Player)]
    public void Should_ReturnForbidden_When_NonAdministratorPostsEloRule(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = client.PostAsJsonAsync("/api/elo-rules", new CreateEloRuleRequest("Intensiva", 48))
            .GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _eloRuleService.Verify(s => s.CreateEloRule(It.IsAny<CreateEloRuleRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnForbidden_When_OrganizerPutsEloRule()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Organizer));

        using var result = client.PutAsJsonAsync($"/api/elo-rules/{Guid.NewGuid()}",
            new UpdateEloRuleRequest("Intensiva", 48)).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _eloRuleService.Verify(s => s.UpdateEloRule(It.IsAny<Guid>(), It.IsAny<UpdateEloRuleRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_AnonymousListsEloRules()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = client.GetAsync("/api/elo-rules").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _eloRuleService.Verify(s => s.GetEloRules(), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_EloRuleDoesNotExist()
    {
        var id = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("No se encontró la regla de ELO.", NotificationErrorKind.NotFound);
        _eloRuleService.Setup(s => s.GetEloRule(id)).Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.GetAsync($"/api/elo-rules/{id}").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
    }

    [TestMethod]
    public void Should_ReturnConflict_When_EloRuleNameAlreadyExists()
    {
        var notification = new Notification();
        notification.AddError("El nombre ya está registrado.", NotificationErrorKind.Conflict);
        _eloRuleService.Setup(s => s.CreateEloRule(It.IsAny<CreateEloRuleRequest>())).Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/elo-rules", new CreateEloRuleRequest("Intensiva", 48))
            .GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
    }

    [TestMethod]
    public void Should_ReturnRulesFromRepository_When_EloRuleDependenciesAreComposed()
    {
        var rule = CreateRule();
        var repository = new Mock<IEloRuleRepository>(MockBehavior.Strict);
        repository.Setup(r => r.GetAll()).Returns([rule]);
        using var app = CreateComposedApplication(repository.Object);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.GetAsync("/api/elo-rules").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<EloRuleResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(rule.Id, response.Single().Id);
        repository.VerifyAll();
    }
}
