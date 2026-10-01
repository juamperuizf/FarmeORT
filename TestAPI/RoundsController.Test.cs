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
public class RoundsControllerTests
{
    private readonly Mock<IRoundService> _roundService = new();

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_roundService.Object);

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
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(organizerId, Role.Organizer));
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
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), role));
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
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(organizerId, Role.Organizer));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{tournamentId}/rounds");

        using var result = client.Send(request);

        Assert.AreEqual(status, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Round generation was rejected." }, response.Errors.ToArray());
        _roundService.VerifyAll();
    }
}
