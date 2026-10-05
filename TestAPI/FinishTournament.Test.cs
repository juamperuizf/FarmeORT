using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DataAccess.Randomization;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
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
public class FinishTournamentTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();

    private WebApplication CreateComposedApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddFarmeOrtServices(
            "Server=localhost;Database=FinishTournamentTests;Integrated Security=True;TrustServerCertificate=True",
            TestJwt.SigningKey);
        builder.Services.AddSingleton(_tournamentRepository.Object);
        builder.Services.AddSingleton(_enrollmentRepository.Object);
        TestJwt.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private (Tournament Tournament, Enrollment Champion) GivenTournamentReadyToFinish()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "organizer@mail.com", "organizer",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer!);
        var enrollments = Enumerable.Range(0, 4).Select(number =>
            Enrollment.Create(User.Create("Ana", "Gomez", $"player{number}@mail.com", $"player{number}",
                "hashed-value", new DateOnly(1990, 1, 1), Role.Player).User!, tournament!, DateTime.UtcNow, false,
                number, []).Enrollment!).ToList();
        var round = tournament!.GenerateRound(enrollments.Select(enrollment => enrollment.Player).ToList(),
            new EloDescendingPairing(), new RandomPlayerSelector(Random.Shared)).Round!;
        foreach(var battle in round.Battles)
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Finished);
        }

        // La eliminación de perdedores llega por Resolve Battle; este fixture representa el estado final.
        foreach(var eliminated in enrollments.Skip(1))
        {
            typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(eliminated, EnrollmentStatus.Eliminated);
        }

        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id))
            .Returns([enrollments[0]]);
        return (tournament, enrollments[0]);
    }

    [TestMethod]
    public void Should_ReturnOkAndPersistChampion_When_FinishDependenciesAreComposed()
    {
        var (tournament, champion) = GivenTournamentReadyToFinish();
        using var app = CreateComposedApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(tournament.Organizer.Id, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournament.Id}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Finished"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<FinishTournamentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("Finished", response.Status);
        Assert.AreEqual(champion.Player.Id, response.ChampionId);
        Assert.AreEqual(champion.Player.Nickname, response.ChampionNickname);
        Assert.AreSame(champion.Player, tournament.Champion);
        _tournamentRepository.Verify(repository => repository.Update(tournament), Times.Once);
    }

    [TestMethod]
    [DataRow(false, HttpStatusCode.Forbidden)]
    [DataRow(true, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedStatusWithoutSaving_When_ComposedFinishIsRejected(bool tournamentIsOpen,
        HttpStatusCode expectedStatus)
    {
        var (tournament, _) = GivenTournamentReadyToFinish();
        if(tournamentIsOpen)
        {
            typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Open);
        }

        var actorId = tournamentIsOpen ? tournament.Organizer.Id : Guid.NewGuid();
        using var app = CreateComposedApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(actorId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournament.Id}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Finished"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(expectedStatus, result.StatusCode);
        Assert.IsNull(tournament.Champion);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }
}
