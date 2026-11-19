using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DataAccess.Security;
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
using ServiceFactory;
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class SkillImportersControllerTests
{
    private readonly Mock<ISkillImportService> _skillImportService = new(MockBehavior.Strict);

    private static string TokenFor(Role role)
    {
        return new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), role);
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(SkillImportersController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_skillImportService.Object);

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnImportersWithTheirParameters_When_AdministratorListsImporters()
    {
        _skillImportService.Setup(s => s.GetImporters()).Returns([
            new ImporterResponse("json", [new ImporterParameterResponse("path", "JSON file path", "FilePath", true)])
        ]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.GetAsync("/api/skill-importers").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<ImporterResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual("json", response[0].Name);
        Assert.HasCount(1, response[0].Parameters);
        Assert.AreEqual("path", response[0].Parameters[0].Name);
        Assert.AreEqual("JSON file path", response[0].Parameters[0].Label);
        Assert.AreEqual("FilePath", response[0].Parameters[0].Type);
        Assert.IsTrue(response[0].Parameters[0].IsRequired);
        _skillImportService.VerifyAll();
    }

    [TestMethod]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Player)]
    public void Should_ReturnForbiddenAndNotImport_When_NonAdministratorImportsSkills(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = client.PostAsJsonAsync("/api/skill-importers/json/imports",
            new ImportSkillsRequest(new Dictionary<string, string> { ["path"] = "skills.json" })).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _skillImportService.Verify(s => s.Import(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<ImportSkillsRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnTheImportReport_When_AdministratorImportsSkills()
    {
        _skillImportService.Setup(s => s.Import(It.IsAny<Guid>(), "json", It.Is<ImportSkillsRequest>(r =>
                r.Values != null && r.Values["path"] == "skills.json")))
            .Returns((new ImportSkillsResponse(2, [new RejectedSkillResponse(3, "SKILL3", "Difficulty is invalid.")]),
                new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/skill-importers/json/imports",
            new ImportSkillsRequest(new Dictionary<string, string> { ["path"] = "skills.json" })).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<ImportSkillsResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(2, response.Imported);
        Assert.HasCount(1, response.Rejected);
        Assert.AreEqual(3, response.Rejected[0].Position);
        Assert.AreEqual("SKILL3", response.Rejected[0].Code);
        Assert.AreEqual("Difficulty is invalid.", response.Rejected[0].Reason);
        _skillImportService.VerifyAll();
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    public void Should_ReturnTheErrorOfTheService_When_TheImportFails(NotificationErrorKind kind,
        HttpStatusCode expectedStatus)
    {
        var notification = new Notification();
        notification.AddError("The import failed.", kind);
        _skillImportService.Setup(s => s.Import(It.IsAny<Guid>(), "json", It.IsAny<ImportSkillsRequest>()))
            .Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateClient(app, Role.Administrator);

        using var result = PostImport(client);

        Assert.AreEqual(expectedStatus, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "The import failed." }, response.Errors.ToArray());
        _skillImportService.VerifyAll();
    }

    private static HttpClient CreateClient(WebApplication app, Role role)
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));
        return client;
    }

    private static HttpResponseMessage PostImport(HttpClient client)
    {
        return client.PostAsJsonAsync("/api/skill-importers/json/imports",
            new ImportSkillsRequest(new Dictionary<string, string>())).GetAwaiter().GetResult();
    }

    [TestMethod]
    public void Should_ReturnNoImporters_When_ComposedApplicationHasAnEmptyPluginsFolder()
    {
        var pluginsDirectory = Path.Combine(Path.GetTempPath(), "farmeort-empty-plugins-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pluginsDirectory);
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(SkillImportersController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddFarmeOrtServices(
            "Server=localhost;Database=ImporterTests;Integrated Security=True;TrustServerCertificate=True",
            JwtTestHelper.SigningKey, pluginsDirectory);
        JwtTestHelper.AllowCurrentUsers(builder.Services);
        using var app = builder.Build();
        app.MapControllers();
        app.Start();
        using var client = CreateClient(app, Role.Administrator);

        using var result = client.GetAsync("/api/skill-importers").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<ImporterResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.IsEmpty(response);
        Directory.Delete(pluginsDirectory);
    }

    [TestMethod]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Player)]
    public void Should_ReturnForbiddenAndNotList_When_NonAdministratorListsImporters(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = CreateClient(app, role);

        using var result = client.GetAsync("/api/skill-importers").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _skillImportService.Verify(s => s.GetImporters(), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_AnonymousUserListsImporters()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = client.GetAsync("/api/skill-importers").GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _skillImportService.Verify(s => s.GetImporters(), Times.Never);
    }

    [TestMethod]
    public void Should_PassAdministratorAsActor_When_AdministratorImportsSkills()
    {
        var administratorId = Guid.NewGuid();
        _skillImportService.Setup(s => s.Import(administratorId, "json", It.IsAny<ImportSkillsRequest>()))
            .Returns((new ImportSkillsResponse(0, []), new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(administratorId, Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/skill-importers/json/imports",
            new { values = new Dictionary<string, string> { ["path"] = "skills.json" } }).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _skillImportService.VerifyAll();
    }
}
