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
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer);
        Assert.IsNotNull(tournament);
        return Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(AuthController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_service.Object);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static void Authenticate(HttpClient client, Guid userId, Role role)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(userId, role));
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public async Task Should_ReturnEnrollmentsWithFilters_When_AuthenticatedUserQueries(Role role)
    {
        var enrollment = CreateEnrollment();
        var actorId = Guid.NewGuid();
        var from = new DateTime(2026, 9, 1);
        var to = new DateTime(2026, 10, 1);
        _service.Setup(s => s.GetEnrollments(actorId, role, It.Is<GetEnrollmentsQuery>(query =>
                query.TournamentId == enrollment.Tournament.Id && query.Status == "Accepted"
                && query.DateFrom == from && query.DateTo == to)))
            .ReturnsAsync(([enrollment], new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, actorId, role);

        using var result = await client.GetAsync($"/api/enrollments?tournamentId={enrollment.Tournament.Id}"
            + "&status=Accepted&dateFrom=2026-09-01&dateTo=2026-10-01");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<List<EnrollmentResponse>>();
        Assert.IsNotNull(response);
        Assert.AreEqual(enrollment.Id, response.Single().Id);
        _service.VerifyAll();
    }

    [TestMethod]
    public async Task Should_ReturnCancelledEnrollment_When_PlayerCancelsOwnEnrollment()
    {
        var enrollment = CreateEnrollment();
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, EnrollmentStatus.Cancelled);
        _service.Setup(s => s.Cancel(enrollment.Player.Id, enrollment.Id)).ReturnsAsync((enrollment, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, enrollment.Player.Id, Role.Player);

        using var result = await client.PostAsync($"/api/enrollments/{enrollment.Id}/cancel", null);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<EnrollmentResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(enrollment.Id, response.Id);
        Assert.AreEqual("Cancelled", response.Status);
        Assert.AreEqual(enrollment.RegisteredAt, response.RegisteredAt);
        _service.Verify(s => s.Cancel(enrollment.Player.Id, enrollment.Id), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnCreated_When_PlayerEnrollsInTournament()
    {
        var enrollment = CreateEnrollment();
        _service.Setup(s => s.Enroll(enrollment.Player.Id, enrollment.Tournament.Id))
            .ReturnsAsync((enrollment, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        Authenticate(client, enrollment.Player.Id, Role.Player);

        using var result = await client.PostAsync($"/api/tournaments/{enrollment.Tournament.Id}/enrollments", null);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.IsNull(result.Headers.Location);
        var response = await result.Content.ReadFromJsonAsync<EnrollmentResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(enrollment.Id, response.Id);
        Assert.AreEqual("Accepted", response.Status);
        Assert.AreEqual(enrollment.Player.Nickname, response.PlayerNickname);
        Assert.AreEqual(enrollment.Player.Elo, response.PlayerElo);
        _service.Verify(s => s.Enroll(enrollment.Player.Id, enrollment.Tournament.Id), Times.Once);
    }
}
