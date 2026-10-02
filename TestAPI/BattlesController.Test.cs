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
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class BattlesControllerTests
{
    private readonly Mock<IBattleService> _battleService = new();

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_battleService.Object);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_SkillLaunchTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{Guid.NewGuid()}/skills");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_BattleResolutionTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{Guid.NewGuid()}/resolve");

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
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{Guid.NewGuid()}/resolve");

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
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{battleId}/resolve")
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
    public void Should_ReturnLaunchResult_When_PlayerPostsDeclaredSkill()
    {
        var playerId = Guid.NewGuid();
        var battleId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        _battleService.Setup(service => service.LaunchSkill(playerId, battleId,
                It.Is<LaunchSkillRequest>(request => request.SkillId == skillId)))
            .Returns((new LaunchSkillResponse(1, "Pending", "secondPlayer"), new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = CreateAuthenticatedClient(app, playerId);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{battleId}/skills")
        {
            Content = JsonContent.Create(new LaunchSkillRequest(skillId))
        };

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<LaunchSkillResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.TurnNumber);
        Assert.AreEqual("Pending", response.BattleStatus);
        Assert.AreEqual("secondPlayer", response.NextPlayerNickname);
        _battleService.VerifyAll();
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
        var battle = new BattleResponse(Guid.NewGuid(), 1, new PlayerSummaryResponse("alpha", 1250),
            new PlayerSummaryResponse("beta", 1150), "Pending", "alpha", null);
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
        var detail = new BattleDetailResponse(Guid.NewGuid(), 2, new PlayerSummaryResponse("alpha", 1216),
            new PlayerSummaryResponse("beta", 1184), "Finished", null, "alpha", "Alpha landed the better skills.",
            16, -16, [new SkillLaunchResponse(1, "alpha", skillId, "Six-Seven", launchedAt)]);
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
        Assert.IsNull(response.CurrentPlayerNickname);
        Assert.AreEqual("alpha", response.WinnerNickname);
        Assert.AreEqual("Alpha landed the better skills.", response.Comment);
        Assert.AreEqual(16, response.EloChangePlayerA);
        Assert.AreEqual(-16, response.EloChangePlayerB);
        var launch = response.Launches.Single();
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

    private static HttpClient CreateAuthenticatedClient(WebApplication app, Guid playerId, Role role = Role.Player)
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(playerId, role));
        return client;
    }
}
