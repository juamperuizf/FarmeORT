using System.Net;
using System.Text.Json;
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
public class RankingControllerTests
{
    private readonly Mock<IRankingService> _rankingService = new();
    private readonly Mock<IRankingRepository> _rankingRepository = new();
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_rankingService.Object);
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
            "Server=localhost;Database=RankingTests;Integrated Security=True;TrustServerCertificate=True",
            JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_rankingRepository.Object);
        builder.Services.AddSingleton(_tournamentRepository.Object);
        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static Tournament CreateTournament()
    {
        var organizer = User.Create("Ana", "Gomez", "organizer@mail.com", "organizer", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Organizer).User!;
        return Tournament.Create("TORNEO1", "Copa FarmeORT", "Tournament description for a ranking",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
    }

    private static HttpResponseMessage Get(HttpClient client, string uri)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        return client.Send(request);
    }

    [TestMethod]
    public void Should_ReturnRankingToAnonymousUser_When_RankingDependenciesAreComposed()
    {
        var tournament = CreateTournament();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _rankingRepository.Setup(repository => repository.GetStandings(It.Is<RankingFilter>(filter =>
                filter.Top == 10 && filter.TournamentId == tournament.Id)))
            .Returns([new PlayerStanding("alpha", 1250, 3, 1), new PlayerStanding("beta", 1150, 1, 3)]);
        using var app = CreateComposedApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var ranking = Get(client, $"/api/ranking?tournamentId={tournament.Id}");
        using var invalidTop = Get(client, "/api/ranking?top=0");
        using var unknownTournament = Get(client, $"/api/ranking?tournamentId={Guid.NewGuid()}");

        Assert.AreEqual(HttpStatusCode.OK, ranking.StatusCode);
        var entries = JsonSerializer.Deserialize<List<RankingEntryResponse>>(ranking.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(entries);
        CollectionAssert.AreEqual(new[] { 1, 2 }, entries.Select(entry => entry.Position).ToArray());
        CollectionAssert.AreEqual(new[] { "alpha", "beta" }, entries.Select(entry => entry.Nickname).ToArray());
        CollectionAssert.AreEqual(new[] { 3, 1 }, entries.Select(entry => entry.Wins).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 3 }, entries.Select(entry => entry.Losses).ToArray());
        Assert.AreEqual(HttpStatusCode.BadRequest, invalidTop.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, unknownTournament.StatusCode);
    }

    [TestMethod]
    public void Should_ReturnRankingWithFilters_When_AnonymousUserQueries()
    {
        var tournamentId = Guid.NewGuid();
        var ranking = new List<RankingEntryResponse>
        {
            new(1, "alpha", 1250, 3, 1),
            new(2, "beta", 1150, 1, 3),
        };
        _rankingService.Setup(service => service.GetRanking(It.Is<GetRankingQuery>(query =>
                query.Top == 5 && query.TournamentId == tournamentId)))
            .Returns((ranking, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/ranking?top=5&tournamentId={tournamentId}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<RankingEntryResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(2, response);
        Assert.AreEqual(1, response[0].Position);
        Assert.AreEqual("alpha", response[0].Nickname);
        Assert.AreEqual(1250, response[0].Elo);
        Assert.AreEqual(3, response[0].Wins);
        Assert.AreEqual(1, response[0].Losses);
        Assert.AreEqual(2, response[1].Position);
        Assert.AreEqual("beta", response[1].Nickname);
        _rankingService.VerifyAll();
    }

    [TestMethod]
    public void Should_QueryWithoutFilters_When_NoParametersAreGiven()
    {
        _rankingService.Setup(service => service.GetRanking(It.Is<GetRankingQuery>(query =>
                query.Top == null && query.TournamentId == null)))
            .Returns(([], new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/ranking");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<RankingEntryResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.IsEmpty(response);
        _rankingService.VerifyAll();
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    public void Should_ReturnExpectedStatus_When_RankingServiceRejectsQuery(NotificationErrorKind kind,
        HttpStatusCode expected)
    {
        var notification = new Notification();
        notification.AddError("Expected ranking failure.", kind);
        _rankingService.Setup(service => service.GetRanking(It.IsAny<GetRankingQuery>()))
            .Returns((null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/ranking?top=0");

        using var result = client.Send(request);

        Assert.AreEqual(expected, result.StatusCode);
        using var responseBody = new StreamReader(result.Content.ReadAsStream());
        StringAssert.Contains(responseBody.ReadToEnd(), "Expected ranking failure.");
        _rankingService.VerifyAll();
    }

    [TestMethod]
    [DataRow("top=invalid")]
    [DataRow("tournamentId=invalid")]
    public void Should_ReturnBadRequestWithoutCallingService_When_RankingQueryCannotBeBound(string query)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/ranking?{query}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _rankingService.VerifyNoOtherCalls();
    }
}
