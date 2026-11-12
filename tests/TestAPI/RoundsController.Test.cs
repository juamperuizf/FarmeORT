using System.Net;
using System.Net.Http.Headers;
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
public class RoundsControllerTests
{
    private readonly Mock<IRoundService> _roundService = new();
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IAuditRepository> _auditRepository = new();

    private WebApplication CreateApplication(bool realServices = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        if(realServices)
        {
            builder.Services.AddFarmeOrtServices("Server=localhost;Database=RoundTests;Integrated Security=True;TrustServerCertificate=True",
                JwtTestHelper.SigningKey);
            builder.Services.AddSingleton(_tournamentRepository.Object);
            builder.Services.AddSingleton(_enrollmentRepository.Object);
            builder.Services.AddSingleton(_userRepository.Object);
            builder.Services.AddSingleton(_auditRepository.Object);
        }
        else
        {
            builder.Services.AddSingleton(_roundService.Object);
        }

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_RoundTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/rounds");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        Assert.AreEqual("Bearer", result.Headers.WwwAuthenticate.SingleOrDefault()?.Scheme);
    }

    [TestMethod]
    public void Should_ReturnCreated_When_OrganizerGeneratesRoundWithoutBody()
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var battleId = Guid.NewGuid();
        _roundService.Setup(service => service.GenerateRound(organizerId, tournamentId))
            .Returns((new RoundGenerationResponse(1, [new BattleCreatedResponse(battleId, "first", "second", "first")]),
                new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(organizerId, Role.Organizer));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{tournamentId}/rounds");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        var response = JsonSerializer.Deserialize<RoundGenerationResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.RoundNumber);
        Assert.HasCount(1, response.Battles);
        Assert.AreEqual(battleId, response.Battles[0].Id);
        Assert.AreEqual("first", response.Battles[0].PlayerANickname);
        Assert.AreEqual("second", response.Battles[0].PlayerBNickname);
        Assert.AreEqual("first", response.Battles[0].StartingPlayerNickname);
        _roundService.VerifyAll();
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbidden_When_RoundCallerIsNotOrganizer(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), role));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/rounds");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _roundService.Verify(service => service.GenerateRound(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedError_When_RoundServiceRejectsGeneration(NotificationErrorKind kind, HttpStatusCode status)
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Round generation was rejected.", kind);
        _roundService.Setup(service => service.GenerateRound(organizerId, tournamentId)).Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(organizerId, Role.Organizer));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{tournamentId}/rounds");

        using var result = client.Send(request);

        Assert.AreEqual(status, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Round generation was rejected." }, response.Errors.ToArray());
        _roundService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnCreated_When_RoundDependenciesAreComposed()
    {
        var (tournament, players) = GivenFullTournament();
        using var app = CreateApplication(true);
        app.Start();
        using var client = CreateAuthenticatedClient(app, tournament.Organizer.Id, Role.Organizer);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{tournament.Id}/rounds");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        var response = JsonSerializer.Deserialize<RoundGenerationResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.RoundNumber);
        Assert.HasCount(2, response.Battles);
        CollectionAssert.AreEquivalent(players.Select(player => player.Nickname).ToArray(),
            response.Battles.SelectMany(battle => new[] { battle.PlayerANickname, battle.PlayerBNickname }).ToArray());
        Assert.IsTrue(response.Battles.All(battle => battle.StartingPlayerNickname == battle.PlayerANickname
            || battle.StartingPlayerNickname == battle.PlayerBNickname));
        _tournamentRepository.Verify(repository => repository.AddRound(It.IsAny<Round>()), Times.Once);
        _auditRepository.Verify(repository => repository.Stage(It.Is<AuditEntry>(entry =>
            entry.EntityId == tournament.Id && entry.UserNickname == "organizer"
            && entry.Description == "First round generated. Tournament started.")), Times.Once);
    }

    private (Tournament Tournament, IReadOnlyList<User> Players) GivenFullTournament()
    {
        var organizer = CreateUser("organizer", Role.Organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        var players = Enumerable.Range(1, 4).Select(number => CreateUser($"player{number}", Role.Player)).ToList();
        var accepted = players.Select((player, index) =>
            Enrollment.Create(player, tournament, DateTime.UtcNow, false, index, []).Enrollment!).ToList();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id)).Returns(accepted);
        _userRepository.Setup(repository => repository.GetById(organizer.Id)).Returns(organizer);
        return (tournament, players);
    }

    private static User CreateUser(string nickname, Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname,
            "hashed-value", new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static HttpClient CreateAuthenticatedClient(WebApplication app, Guid userId, Role role)
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(userId, role));
        return client;
    }
}
