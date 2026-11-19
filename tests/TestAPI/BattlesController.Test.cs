using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DataAccess.Security;
using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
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
public class BattlesControllerTests
{
    private readonly Mock<IBattleService> _battleService = new();
    private readonly Mock<IBattleRepository> _battleRepository = new(MockBehavior.Strict);
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_battleService.Object);
        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private WebApplication CreateComposedApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddFarmeOrtServices(
            "Server=localhost;Database=BattleTests;Integrated Security=True;TrustServerCertificate=True",
            JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_battleRepository.Object);
        builder.Services.AddSingleton(_tournamentRepository.Object);
        builder.Services.AddSingleton(_enrollmentRepository.Object);
        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static Battle CreateBattle()
    {
        var organizer = CreateUser("organizer", Role.Organizer);
        var tournament = Tournament.Create("TORNEO1", "Copa FarmeORT", "Tournament description for a battle",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
        var players = Enumerable.Range(1, 4).Select(number => CreateUser($"player{number}", Role.Player)).ToList();
        foreach(var player in players)
        {
            Assert.IsNotNull(Enrollment.Create(player, tournament, DateTime.UtcNow, false,
                tournament.Enrollments.Count, []).Enrollment);
        }

        var selector = new Mock<IRandomPlayerSelector>();
        selector.Setup(random => random.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User first, User _) => first);
        return tournament.GenerateRound(players, new EloDescendingPairing(), selector.Object).Round!.Battles[0];
    }

    private static User CreateUser(string nickname, Role role)
    {
        var user = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(1990, 1, 1), role).User;
        Assert.IsNotNull(user);
        return user;
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_SkillLaunchTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{Guid.NewGuid()}/launches");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_BattleResolutionTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/battles/{Guid.NewGuid()}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbidden_When_BattleResolutionCallerIsNotOrganizer(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid(), role);
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/battles/{Guid.NewGuid()}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _battleService.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnResolvedBattle_When_OrganizerPostsWinnerAndComment()
    {
        var organizerId = Guid.NewGuid();
        var battleId = Guid.NewGuid();
        var winnerId = Guid.NewGuid();
        const string comment = "The opponent did not appear for the battle.";
        _battleService.Setup(service => service.ResolveBattle(organizerId, battleId,
                It.Is<ResolveBattleRequest>(request => request.WinnerPlayerId == winnerId &&
                    request.Comment == comment)))
            .Returns((new ResolveBattleResponse("Finished", "winner", 16, -16, 1216, 1184), new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, organizerId, Role.Organizer);
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/battles/{battleId}")
        {
            Content = JsonContent.Create(new ResolveBattleRequest(winnerId, comment))
        };

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<ResolveBattleResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("Finished", response.Status);
        Assert.AreEqual("winner", response.WinnerNickname);
        Assert.AreEqual(16, response.EloChangePlayerA);
        Assert.AreEqual(-16, response.EloChangePlayerB);
        Assert.AreEqual(1216, response.NewEloPlayerA);
        Assert.AreEqual(1184, response.NewEloPlayerB);
        _battleService.VerifyAll();
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedStatus_When_BattleServiceRejectsResolution(NotificationErrorKind kind,
        HttpStatusCode expected)
    {
        var organizerId = Guid.NewGuid();
        var battleId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Expected resolution failure.", kind);
        _battleService.Setup(service => service.ResolveBattle(organizerId, battleId,
                It.IsAny<ResolveBattleRequest>()))
            .Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, organizerId, Role.Organizer);
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/battles/{battleId}")
        {
            Content = JsonContent.Create(new ResolveBattleRequest(Guid.NewGuid(),
                "The opponent did not appear for the battle."))
        };

        using var result = client.Send(request);

        Assert.AreEqual(expected, result.StatusCode);
        using var responseBody = new StreamReader(result.Content.ReadAsStream());
        StringAssert.Contains(responseBody.ReadToEnd(), "Expected resolution failure.");
        _battleService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnCreatedWithLocation_When_PlayerPostsDeclaredSkill()
    {
        var playerId = Guid.NewGuid();
        var battleId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        var launchId = Guid.NewGuid();
        _battleService.Setup(service => service.LaunchSkill(playerId, battleId,
                It.Is<LaunchSkillRequest>(request => request.SkillId == skillId)))
            .Returns((new LaunchSkillResponse(launchId, 1, "Pending", "secondPlayer"), new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, playerId);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{battleId}/launches")
        {
            Content = JsonContent.Create(new LaunchSkillRequest(skillId))
        };

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.AreEqual($"/api/battles/{battleId}/launches/{launchId}", result.Headers.Location?.OriginalString);
        var response = JsonSerializer.Deserialize<LaunchSkillResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(launchId, response.Id);
        Assert.AreEqual(1, response.TurnNumber);
        Assert.AreEqual("Pending", response.BattleStatus);
        Assert.AreEqual("secondPlayer", response.NextPlayerNickname);
        _battleService.VerifyAll();
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedStatus_When_BattleServiceRejectsLaunch(NotificationErrorKind kind,
        HttpStatusCode expected)
    {
        var playerId = Guid.NewGuid();
        var battleId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Expected launch failure.", kind);
        _battleService.Setup(service => service.LaunchSkill(playerId, battleId, It.IsAny<LaunchSkillRequest>()))
            .Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, playerId);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{battleId}/launches")
        {
            Content = JsonContent.Create(new LaunchSkillRequest(Guid.NewGuid()))
        };

        using var result = client.Send(request);

        Assert.AreEqual(expected, result.StatusCode);
        using var responseBody = new StreamReader(result.Content.ReadAsStream());
        StringAssert.Contains(responseBody.ReadToEnd(), "Expected launch failure.");
        _battleService.VerifyAll();
    }

    [TestMethod]
    [DataRow("?myTurn=true", true)]
    [DataRow("?myTurn=false", false)]
    [DataRow("", false)]
    public void Should_ReturnMyBattlesWithTurnFilter_When_PlayerConsultsOwnCollection(string query, bool myTurn)
    {
        var battle = CreateBattle();
        var player = battle.CurrentPlayer!;
        var opponent = battle.PlayerA.Id == player.Id ? battle.PlayerB : battle.PlayerA;
        _battleRepository.Setup(repository => repository.GetByParticipant(player.Id, myTurn)).Returns([battle]);
        using var app = CreateComposedApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, player.Id);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/me/battles{query}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var turn = ReadBody<JsonElement>(result)[0];
        Assert.AreEqual(battle.Id, turn.GetProperty("id").GetGuid());
        Assert.AreEqual(battle.Round.Tournament.Name, turn.GetProperty("tournamentName").GetString());
        Assert.AreEqual(battle.Round.Number, turn.GetProperty("round").GetInt32());
        Assert.AreEqual(opponent.Nickname, turn.GetProperty("opponentNickname").GetString());
        Assert.IsTrue(turn.GetProperty("isMyTurn").GetBoolean());
        _battleRepository.VerifyAll();
    }

    [TestMethod]
    [DataRow(null, HttpStatusCode.Unauthorized)]
    [DataRow(Role.Organizer, HttpStatusCode.Forbidden)]
    [DataRow(Role.Administrator, HttpStatusCode.Forbidden)]
    public void Should_RejectMyBattlesQuery_When_ActorIsNotAnAuthenticatedPlayer(Role? role, HttpStatusCode status)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = role is null
            ? new HttpClient { BaseAddress = new Uri(app.Urls.Single()) }
            : CreateAuthenticatedClient(app, Guid.NewGuid(), role.Value);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me/battles?myTurn=true");

        using var result = client.Send(request);

        Assert.AreEqual(status, result.StatusCode);
        _battleService.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_BattlesQueryTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/battles?tournamentId={Guid.NewGuid()}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _battleService.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnBattlesWithFilters_When_AuthenticatedUserQueries(Role role)
    {
        var actorId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var playerId = Guid.NewGuid();
        var battle = new BattleResponse(Guid.NewGuid(), 1, new BattleParticipantResponse(playerId, "alpha", 1250),
            new BattleParticipantResponse(Guid.NewGuid(), "beta", 1150), "Pending", "alpha", null);
        _battleService.Setup(service => service.GetBattles(actorId, role, It.Is<GetBattlesQuery>(query =>
                query.TournamentId == tournamentId && query.Status == "Pending" && query.Round == 1
                && query.PlayerId == playerId)))
            .Returns(([battle], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, actorId, role);
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"/api/battles?tournamentId={tournamentId}&status=Pending&round=1&playerId={playerId}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<BattleResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        var returned = response.Single();
        Assert.AreEqual(battle.Id, returned.Id);
        Assert.AreEqual(1, returned.Round);
        Assert.AreEqual("alpha", returned.PlayerA.Nickname);
        Assert.AreEqual(1250, returned.PlayerA.Elo);
        Assert.AreEqual("beta", returned.PlayerB.Nickname);
        Assert.AreEqual(1150, returned.PlayerB.Elo);
        Assert.AreEqual("Pending", returned.Status);
        Assert.AreEqual("alpha", returned.CurrentPlayerNickname);
        Assert.IsNull(returned.WinnerNickname);
        _battleService.VerifyAll();
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    public void Should_ReturnExpectedStatus_When_BattleServiceRejectsQuery(NotificationErrorKind kind,
        HttpStatusCode expected)
    {
        var actorId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Expected battles failure.", kind);
        _battleService.Setup(service => service.GetBattles(actorId, Role.Player, It.IsAny<GetBattlesQuery>()))
            .Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, actorId);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/battles?tournamentId={Guid.NewGuid()}");

        using var result = client.Send(request);

        Assert.AreEqual(expected, result.StatusCode);
        using var responseBody = new StreamReader(result.Content.ReadAsStream());
        StringAssert.Contains(responseBody.ReadToEnd(), "Expected battles failure.");
        _battleService.VerifyAll();
    }

    [TestMethod]
    [DataRow("status=unknown")]
    [DataRow("status=999")]
    [DataRow("tournamentId=invalid")]
    [DataRow("round=invalid")]
    [DataRow("playerId=invalid")]
    public void Should_ReturnBadRequestWithoutCallingService_When_BattleQueryCannotBeBound(string query)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, Guid.NewGuid());
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/battles?{query}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _battleService.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_BattleDetailTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/battles/{Guid.NewGuid()}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _battleService.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnBattleDetail_When_AuthenticatedUserConsultsBattle(Role role)
    {
        var actorId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        var launchedAt = new DateTime(2026, 10, 2, 18, 30, 0, DateTimeKind.Utc);
        var detail = new BattleDetailResponse(Guid.NewGuid(), Guid.NewGuid(), 2,
            new BattleParticipantResponse(Guid.NewGuid(), "alpha", 1216),
            new BattleParticipantResponse(Guid.NewGuid(), "beta", 1184), "Finished", null, null, "alpha",
            "Alpha landed the better skills.",
            16, -16, [new SkillLaunchResponse(Guid.NewGuid(), 1, "alpha", skillId, "Six-Seven", launchedAt)]);
        _battleService.Setup(service => service.GetBattle(actorId, role, detail.Id))
            .Returns((detail, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, actorId, role);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/battles/{detail.Id}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<BattleDetailResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(detail.Id, response.Id);
        Assert.AreEqual(2, response.Round);
        Assert.AreEqual("alpha", response.PlayerA.Nickname);
        Assert.AreEqual(1216, response.PlayerA.Elo);
        Assert.AreEqual("beta", response.PlayerB.Nickname);
        Assert.AreEqual(1184, response.PlayerB.Elo);
        Assert.AreEqual("Finished", response.Status);
        Assert.IsNull(response.CurrentPlayerId);
        Assert.IsNull(response.CurrentPlayerNickname);
        Assert.AreEqual("alpha", response.WinnerNickname);
        Assert.AreEqual("Alpha landed the better skills.", response.Comment);
        Assert.AreEqual(16, response.EloChangePlayerA);
        Assert.AreEqual(-16, response.EloChangePlayerB);
        var launch = response.Launches.Single();
        Assert.AreEqual(detail.Launches.Single().Id, launch.Id);
        Assert.AreEqual(1, launch.TurnNumber);
        Assert.AreEqual("alpha", launch.PlayerNickname);
        Assert.AreEqual(skillId, launch.SkillId);
        Assert.AreEqual("Six-Seven", launch.SkillName);
        Assert.AreEqual(launchedAt, launch.LaunchedAt);
        _battleService.VerifyAll();
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    public void Should_ReturnExpectedStatus_When_BattleServiceRejectsDetail(NotificationErrorKind kind,
        HttpStatusCode expected)
    {
        var actorId = Guid.NewGuid();
        var battleId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Expected battle detail failure.", kind);
        _battleService.Setup(service => service.GetBattle(actorId, Role.Player, battleId))
            .Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, actorId);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/battles/{battleId}");

        using var result = client.Send(request);

        Assert.AreEqual(expected, result.StatusCode);
        using var responseBody = new StreamReader(result.Content.ReadAsStream());
        StringAssert.Contains(responseBody.ReadToEnd(), "Expected battle detail failure.");
        _battleService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnParticipantIdsAndCurrentTurn_When_GettingBattleDetail()
    {
        var (battle, player) = ArrangeBattleConsultedByParticipant();
        using var app = CreateComposedApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, player.Id);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/battles/{battle.Id}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var detail = ReadBody<JsonElement>(result);
        Assert.AreEqual(battle.Round.Tournament.Id, detail.GetProperty("tournamentId").GetGuid());
        Assert.AreEqual(battle.PlayerA.Id, detail.GetProperty("playerA").GetProperty("id").GetGuid());
        Assert.AreEqual(battle.PlayerB.Id, detail.GetProperty("playerB").GetProperty("id").GetGuid());
        Assert.AreEqual(battle.CurrentPlayer!.Id, detail.GetProperty("currentPlayerId").GetGuid());
    }

    [TestMethod]
    public void Should_ReturnParticipantIds_When_ListingBattlesOfTournament()
    {
        var (battle, player) = ArrangeBattleConsultedByParticipant();
        using var app = CreateComposedApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, player.Id);
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"/api/battles?tournamentId={battle.Round.Tournament.Id}&round=1");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var summary = ReadBody<JsonElement>(result)[0];
        Assert.AreEqual(battle.PlayerA.Id, summary.GetProperty("playerA").GetProperty("id").GetGuid());
        Assert.AreEqual(battle.PlayerB.Id, summary.GetProperty("playerB").GetProperty("id").GetGuid());
    }

    [TestMethod]
    public void Should_ReturnBattlesAndDetailToParticipant_When_BattleDependenciesAreComposed()
    {
        var (battle, player) = ArrangeBattleConsultedByParticipant();
        using var app = CreateComposedApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, player.Id);

        using var listRequest = new HttpRequestMessage(HttpMethod.Get,
            $"/api/battles?tournamentId={battle.Round.Tournament.Id}&round=1");
        using var listResult = client.Send(listRequest);
        using var detailRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/battles/{battle.Id}");
        using var detailResult = client.Send(detailRequest);

        Assert.AreEqual(HttpStatusCode.OK, listResult.StatusCode);
        var list = ReadBody<List<BattleResponse>>(listResult);
        Assert.AreEqual(battle.Id, list.Single().Id);
        Assert.AreEqual(player.Nickname, list.Single().PlayerA.Nickname);
        Assert.AreEqual(HttpStatusCode.OK, detailResult.StatusCode);
        var detail = ReadBody<BattleDetailResponse>(detailResult);
        Assert.AreEqual(battle.Id, detail.Id);
        Assert.AreEqual(1, detail.Round);
        Assert.AreEqual("Pending", detail.Status);
        Assert.IsEmpty(detail.Launches);
    }

    private static T ReadBody<T>(HttpResponseMessage result)
    {
        var body = JsonSerializer.Deserialize<T>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(body);
        return body;
    }

    private (Battle Battle, User Player) ArrangeBattleConsultedByParticipant()
    {
        var battle = CreateBattle();
        var tournament = battle.Round.Tournament;
        var player = battle.PlayerA;
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _battleRepository.Setup(repository => repository.GetAll(It.Is<BattleFilter>(filter =>
            filter.TournamentId == tournament.Id && filter.Round == 1))).Returns([battle]);
        _battleRepository.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollmentRepository.Setup(repository => repository.GetAll(It.Is<EnrollmentFilter>(filter =>
                filter.PlayerId == player.Id && filter.TournamentId == tournament.Id)))
            .Returns(tournament.Enrollments.Where(enrollment => enrollment.Player.Id == player.Id).ToList());
        return (battle, player);
    }

    private static HttpClient CreateAuthenticatedClient(WebApplication app, Guid playerId, Role role = Role.Player)
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(playerId, role));
        return client;
    }

    [TestMethod]
    public void Should_MarkSuspendedTournamentAndNoTurn_When_PlayerConsultsBattleOfSuspendedTournament()
    {
        var battle = CreateBattle();
        var player = battle.CurrentPlayer!;
        Assert.IsFalse(battle.Round.Tournament.Suspend("Corte de luz en el estadio").HasErrors);
        _battleRepository.Setup(repository => repository.GetByParticipant(player.Id, false)).Returns([battle]);
        using var app = CreateComposedApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, player.Id);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me/battles");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var turn = ReadBody<JsonElement>(result)[0];
        Assert.AreEqual("Suspended", turn.GetProperty("tournamentStatus").GetString());
        Assert.IsFalse(turn.GetProperty("isMyTurn").GetBoolean());
        _battleRepository.VerifyAll();
    }
}
