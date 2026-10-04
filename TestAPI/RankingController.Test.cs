using System.Net;
using System.Text.Json;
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
public class RankingControllerTests
{
    private readonly Mock<IRankingService> _rankingService = new();

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_rankingService.Object);
        var app = builder.Build();
        app.MapControllers();
        return app;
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
}
