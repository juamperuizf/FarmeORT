using System.Net;
using System.Net.Http.Headers;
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
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class AuditLogsControllerTests
{
    private readonly Mock<IAuditService> _auditService = new(MockBehavior.Strict);

    private static string TokenFor(Role role)
    {
        return new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), role);
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(AuditLogsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_auditService.Object);

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static HttpClient CreateClient(WebApplication app, Role? role)
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        if(role is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role.Value));
        }

        return client;
    }

    [TestMethod]
    public void Should_ReturnEntriesOfFilter_When_AdministratorQueriesAuditLogs()
    {
        var tournamentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var from = new DateTime(2026, 10, 23, 8, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 10, 23, 10, 0, 0, DateTimeKind.Utc);
        var occurredAt = new DateTime(2026, 10, 23, 9, 0, 0, DateTimeKind.Utc);
        var entry = new AuditEntryResponse(Guid.NewGuid(), occurredAt, "Tournament", tournamentId,
            "Tournament suspended. Reason: Power outage at the venue.", userId, "orga");
        _auditService.Setup(service => service.GetEntries(It.Is<GetAuditLogsQuery>(query =>
                query.Entity == "Tournament" && query.EntityId == tournamentId
                && query.From == from && query.To == to)))
            .Returns(([entry], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateClient(app, Role.Administrator);

        using var result = client.GetAsync(
            $"/api/audit-logs?entity=Tournament&entityId={tournamentId}&from=2026-10-23T08:00:00Z&to=2026-10-23T10:00:00Z")
            .GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.AreEqual(1, body.GetArrayLength());
        Assert.AreEqual(entry.Id, body[0].GetProperty("id").GetGuid());
        Assert.AreEqual("Tournament", body[0].GetProperty("entity").GetString());
        Assert.AreEqual(tournamentId, body[0].GetProperty("entityId").GetGuid());
        Assert.AreEqual(entry.Description, body[0].GetProperty("description").GetString());
        Assert.AreEqual("orga", body[0].GetProperty("userNickname").GetString());
        _auditService.VerifyAll();
    }

    [TestMethod]
    [DataRow(Role.Organizer, HttpStatusCode.Forbidden)]
    [DataRow(Role.Player, HttpStatusCode.Forbidden)]
    [DataRow(null, HttpStatusCode.Unauthorized)]
    public void Should_RejectWithoutQuerying_When_ActorIsNotAnAdministrator(Role? role, HttpStatusCode expected)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = CreateClient(app, role);

        using var result = client.GetAsync(
            $"/api/audit-logs?entity=Tournament&entityId={Guid.NewGuid()}&from=2026-10-23T08:00:00Z&to=2026-10-23T10:00:00Z")
            .GetAwaiter().GetResult();

        Assert.AreEqual(expected, result.StatusCode);
        _auditService.Verify(service => service.GetEntries(It.IsAny<GetAuditLogsQuery>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnBadRequestWithErrors_When_AuditQueryIsRejected()
    {
        var notification = new Notification();
        notification.AddError("La fecha y hora desde debe ser anterior a la fecha y hora hasta.");
        _auditService.Setup(service => service.GetEntries(It.IsAny<GetAuditLogsQuery>()))
            .Returns(((IReadOnlyList<AuditEntryResponse>?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateClient(app, Role.Administrator);

        using var result = client.GetAsync(
            $"/api/audit-logs?entity=Tournament&entityId={Guid.NewGuid()}&from=2026-10-23T10:00:00Z&to=2026-10-23T08:00:00Z")
            .GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        var body = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(body);
        CollectionAssert.AreEqual(new[] { "La fecha y hora desde debe ser anterior a la fecha y hora hasta." }, body.Errors.ToArray());
    }
}
