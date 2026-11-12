using System.Net;
using System.Net.Http.Headers;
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
public class EnrollmentsControllerTests
{
    private readonly Mock<IEnrollmentService> _service = new();

    private static User CreateUser(Role role, string nickname)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static Enrollment CreateEnrollment()
    {
        var player = CreateUser(Role.Player, "player1");
        var organizer = CreateUser(Role.Organizer, "organizer1");
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        return Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(AuthController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_service.Object);
        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static void Authenticate(HttpClient client, Guid userId, Role role)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(userId, role));
    }

    [TestMethod]
    [DataRow(false, NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    [DataRow(false, NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(true, NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(true, NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    [DataRow(true, NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    public void Should_ReturnExpectedStatus_When_EnrollmentServiceRejectsOperation(bool cancel,
        NotificationErrorKind kind, HttpStatusCode expected)
    {
        var playerId = Guid.NewGuid();
        var resourceId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Expected enrollment failure.", kind);
        if(cancel)
        {
            _service.Setup(s => s.Cancel(playerId, resourceId)).Returns((null, notification));
        }
        else
        {
            _service.Setup(s => s.Enroll(playerId, resourceId)).Returns((null, notification));
        }

        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, playerId, Role.Player);
        var path = cancel ? $"/api/enrollments/{resourceId}" : $"/api/tournaments/{resourceId}/enrollments";

        using var httpMessage = new HttpRequestMessage(cancel ? HttpMethod.Patch : HttpMethod.Post, path);
        if(cancel)
        {
            httpMessage.Content = System.Net.Http.Json.JsonContent.Create(new ChangeEnrollmentStatusRequest("Cancelled"));
        }

        using var result = client.Send(httpMessage);

        Assert.AreEqual(expected, result.StatusCode);
        using var responseBody = new StreamReader(result.Content.ReadAsStream());
        StringAssert.Contains(responseBody.ReadToEnd(), "Expected enrollment failure.");
        _service.VerifyAll();
    }

    [TestMethod]
    [DataRow("status=unknown")]
    [DataRow("status=999")]
    [DataRow("tournamentId=invalid")]
    [DataRow("dateFrom=invalid")]
    public void Should_ReturnBadRequestWithoutCallingService_When_EnrollmentQueryCannotBeBound(string query)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, Guid.NewGuid(), Role.Player);

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/enrollments?{query}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _service.Verify(s => s.GetEnrollments(It.IsAny<Guid>(), It.IsAny<Role>(), It.IsAny<GetEnrollmentsQuery>()),
            Times.Never);
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void Should_RejectWriteWithoutCallingService_When_ActorIsNotAuthenticatedPlayer(bool cancel,
        bool authenticated)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        if(authenticated)
        {
            Authenticate(client, Guid.NewGuid(), Role.Organizer);
        }

        var id = Guid.NewGuid();
        var path = cancel ? $"/api/enrollments/{id}" : $"/api/tournaments/{id}/enrollments";

        using var httpMessage = new HttpRequestMessage(cancel ? HttpMethod.Patch : HttpMethod.Post, path);
        if(cancel)
        {
            httpMessage.Content = System.Net.Http.Json.JsonContent.Create(new ChangeEnrollmentStatusRequest("Cancelled"));
        }

        using var result = client.Send(httpMessage);

        Assert.AreEqual(authenticated ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, result.StatusCode);
        _service.Verify(s => s.Enroll(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        _service.Verify(s => s.Cancel(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnEnrollmentsWithFilters_When_AuthenticatedUserQueries(Role role)
    {
        var enrollment = CreateEnrollment();
        var actorId = Guid.NewGuid();
        var from = new DateTime(2026, 9, 1);
        var to = new DateTime(2026, 10, 1);
        _service.Setup(s => s.GetEnrollments(actorId, role, It.Is<GetEnrollmentsQuery>(query =>
                query.TournamentId == enrollment.Tournament.Id && query.Status == "Accepted"
                && query.DateFrom == from && query.DateTo == to)))
            .Returns(([enrollment], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, actorId, role);

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/enrollments?tournamentId={enrollment.Tournament.Id}"
            + "&status=Accepted&dateFrom=2026-09-01&dateTo=2026-10-01");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<EnrollmentResponse>>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(enrollment.Id, response.Single().Id);
        _service.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnTournamentStatus_When_EnrollmentsAreListed()
    {
        var enrollment = CreateEnrollment();
        Assert.IsFalse(enrollment.Tournament.Cancel([enrollment]).HasErrors);
        var actorId = Guid.NewGuid();
        _service.Setup(s => s.GetEnrollments(actorId, Role.Player, It.IsAny<GetEnrollmentsQuery>()))
            .Returns(([enrollment], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, actorId, Role.Player);

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/enrollments");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<EnrollmentResponse>>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("Cancelled", response.Single().TournamentStatus);
        _service.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnCancelledEnrollment_When_PlayerCancelsOwnEnrollment()
    {
        var enrollment = CreateEnrollment();
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, EnrollmentStatus.Cancelled);
        _service.Setup(s => s.Cancel(enrollment.Player.Id, enrollment.Id)).Returns((enrollment, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, enrollment.Player.Id, Role.Player);

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/enrollments/{enrollment.Id}")
        {
            Content = System.Net.Http.Json.JsonContent.Create(new ChangeEnrollmentStatusRequest("Cancelled"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<EnrollmentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(enrollment.Id, response.Id);
        Assert.AreEqual("Cancelled", response.Status);
        Assert.AreEqual(enrollment.RegisteredAt, response.RegisteredAt);
        _service.Verify(s => s.Cancel(enrollment.Player.Id, enrollment.Id), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnBadRequestWithoutCallingService_When_EnrollmentPatchStatusIsUnsupported()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, Guid.NewGuid(), Role.Player);
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/enrollments/{Guid.NewGuid()}")
        {
            Content = System.Net.Http.Json.JsonContent.Create(new ChangeEnrollmentStatusRequest("Accepted"))
        };

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _service.Verify(s => s.Cancel(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnCreated_When_PlayerEnrollsInTournament()
    {
        var enrollment = CreateEnrollment();
        _service.Setup(s => s.Enroll(enrollment.Player.Id, enrollment.Tournament.Id))
            .Returns((enrollment, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, enrollment.Player.Id, Role.Player);

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{enrollment.Tournament.Id}/enrollments");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.IsNull(result.Headers.Location);
        var response = JsonSerializer.Deserialize<EnrollmentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(enrollment.Id, response.Id);
        Assert.AreEqual("Accepted", response.Status);
        Assert.AreEqual(enrollment.Player.Nickname, response.PlayerNickname);
        Assert.AreEqual(enrollment.Player.Elo, response.PlayerElo);
        _service.Verify(s => s.Enroll(enrollment.Player.Id, enrollment.Tournament.Id), Times.Once);
    }
}
