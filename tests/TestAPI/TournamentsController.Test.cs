using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using DataAccess.Randomization;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
#pragma warning disable CA1506 // This controller test class covers all tournament HTTP operations in one file.
public class TournamentsControllerTests
{
    private readonly Mock<ITournamentService> _tournamentService = new();

    private static CreateTournamentRequest ValidRequest()
    {
        return new CreateTournamentRequest("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, Guid.NewGuid());
    }

    private static Tournament CreateTournament(int capacity = 16)
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), capacity,
            organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    private static Tournament CreateCancelledTournament()
    {
        var tournament = CreateTournament();
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Cancelled);
        return tournament;
    }

    private static string TokenFor(Role role)
    {
        return new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), role);
    }

    private TournamentsController CreateController()
    {
        var actor = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())], "Test"));
        return new TournamentsController(_tournamentService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = actor } }
        };
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_tournamentService.Object);

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnCreated_When_AdministratorPostsValidTournament()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(It.IsAny<Guid>(), It.IsAny<CreateTournamentRequest>()))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/tournaments")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.AreEqual($"/api/tournaments/{tournament.Id}", result.Headers.Location?.ToString());
        var response = JsonSerializer.Deserialize<TournamentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/tournaments")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _tournamentService.Verify(s => s.CreateTournament(It.IsAny<Guid>(), It.IsAny<CreateTournamentRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbidden_When_RoleIsNotAdministrator(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/tournaments")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.CreateTournament(It.IsAny<Guid>(), It.IsAny<CreateTournamentRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnCreatedWithTournamentData_When_CreationSucceeds()
    {
        var request = ValidRequest();
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(It.IsAny<Guid>(), request)).Returns((tournament, new Notification()));
        var controller = CreateController();

        var result = controller.Create(request) as ObjectResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(StatusCodes.Status201Created, result.StatusCode);
        var response = result.Value as TournamentResponse;
        Assert.IsNotNull(response);
        Assert.AreEqual("TORNEO1", response.Code);
        Assert.AreEqual("Open", response.Status);
    }

    [TestMethod]
    public void Should_ReturnConflict_When_TournamentCodeAlreadyExists()
    {
        var request = ValidRequest();
        var notification = new Notification();
        notification.AddError("El código ya está registrado.", NotificationErrorKind.Conflict);
        _tournamentService.Setup(s => s.CreateTournament(It.IsAny<Guid>(), request)).Returns(((Tournament?)null, notification));
        var controller = CreateController();

        var result = controller.Create(request) as ConflictObjectResult;

        Assert.IsNotNull(result);
        var response = result.Value as ErrorResponse;
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "El código ya está registrado." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnOkWithTournaments_When_AnonymousGetsTournaments()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), false))
            .Returns([tournament]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/tournaments");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<TournamentResponse>>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(tournament.Id, response[0].Id);
    }

    [TestMethod]
    public void Should_IncludeAcceptedEnrollmentsAndOrganizerName_When_TournamentsAreListed()
    {
        var tournament = CreateTournamentWithRound();
        _tournamentService.Setup(service => service.GetTournaments(It.IsAny<GetTournamentsQuery>(), false))
            .Returns([tournament]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/tournaments");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<TournamentResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(4, response.Single().AcceptedEnrollments);
        Assert.AreEqual("Ana Gomez", response.Single().OrganizerName);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_PassIsAuthenticatedTrue_When_TokenIsPresentOnGetTournaments(Role role)
    {
        _tournamentService.Setup(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), It.IsAny<bool>()))
            .Returns([]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/tournaments");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), true), Times.Once);
    }

    [TestMethod]
    public void Should_PassQueryFiltersToService_When_GettingTournamentsWithQueryString()
    {
        _tournamentService.Setup(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), It.IsAny<bool>()))
            .Returns([]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/tournaments?status=Open&dateFrom=2026-10-01&dateTo=2026-10-31&name=copa");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournaments(It.Is<GetTournamentsQuery>(q =>
            q.Status == "Open" && q.DateFrom == new DateTime(2026, 10, 1) && q.DateTo == new DateTime(2026, 10, 31)
            && q.Name == "copa"), false), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnBadRequest_When_StatusFilterIsInvalid_AndNotCallService()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/tournaments?status=NotAStatus");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), It.IsAny<bool>()),
            Times.Never);
    }

    [TestMethod]
    public void Should_ReturnOkWithTournament_When_TournamentExists()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{tournament.Id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentDetailResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
        Assert.AreEqual("TORNEO1", response.Code);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_TournamentDoesNotExist()
    {
        var id = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
        _tournamentService.Setup(s => s.GetTournament(id, false)).Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró el torneo." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_TournamentIdIsNotAGuid()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/tournaments/not-a-guid");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournament(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);
    }

    private static UpdateTournamentRequest ValidUpdateRequest()
    {
        return new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, Guid.NewGuid());
    }

    [TestMethod]
    public void Should_ReturnOkWithUpdatedTournament_When_AdministratorPutsValidTournament()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), tournament.Id, It.IsAny<UpdateTournamentRequest>()))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/tournaments/{tournament.Id}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
        Assert.AreEqual("TORNEO1", response.Code);
    }

    [TestMethod]
    public void Should_PassRequestToService_When_AdministratorPutsTournament()
    {
        var tournament = CreateTournament();
        var organizerId = Guid.NewGuid();
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            new DateTime(2030, 5, 1), new DateTime(2030, 6, 1), 32, organizerId);
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), tournament.Id, It.IsAny<UpdateTournamentRequest>()))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/tournaments/{tournament.Id}")
        {
            Content = JsonContent.Create(request)
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.UpdateTournament(It.IsAny<Guid>(), tournament.Id, It.Is<UpdateTournamentRequest>(r =>
            r.Name == "Copa FarmeORT 2"
            && r.Description == "Descripcion actualizada del torneo valida"
            && r.StartDate == new DateTime(2030, 5, 1)
            && r.EndDate == new DateTime(2030, 6, 1)
            && r.Capacity == 32
            && r.OrganizerId == organizerId)), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnBadRequest_When_TournamentServiceReturnsNotificationOnUpdate()
    {
        var notification = new Notification();
        notification.AddError("El cupo debe ser una potencia de dos entre 4 y 64.");
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
            .Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "El cupo debe ser una potencia de dos entre 4 y 64." },
            response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_TournamentToUpdateDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
            .Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró el torneo." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnConflictWithError_When_TournamentToUpdateIsNotOpen()
    {
        var notification = new Notification();
        notification.AddError("Solo se puede modificar un torneo abierto.", NotificationErrorKind.Conflict);
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
            .Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Solo se puede modificar un torneo abierto." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenIsMissingOnUpdate()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _tournamentService.Verify(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()),
            Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbiddenOnUpdate_When_RoleIsNotAdministrator(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Put, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(ValidUpdateRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()),
            Times.Never);
    }

    [TestMethod]
    public void Should_PassRequiredSkillIdToService_When_GettingTournamentsWithRequiredSkillId()
    {
        var skillId = Guid.NewGuid();
        _tournamentService.Setup(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), It.IsAny<bool>()))
            .Returns([]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments?requiredSkillId={skillId}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournaments(It.Is<GetTournamentsQuery>(q =>
            q.RequiredSkillId == skillId), false), Times.Once);
    }

    [TestMethod]
    public void Should_IncludeRequiredSkills_When_TournamentDetailIsReturned()
    {
        var tournament = CreateTournament();
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        tournament.AddRequiredSkill(skill, []);
        _tournamentService.Setup(s => s.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{tournament.Id}");
        using var result = client.Send(httpMessage);

        var response = JsonSerializer.Deserialize<TournamentDetailResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("SIXSEVEN", response.RequiredSkills.Single().Code);
    }

    [TestMethod]
    public void Should_IncludeAcceptedPlayersAndBracket_When_TournamentDetailIsReturned()
    {
        var tournament = CreateTournamentWithRound();
        _tournamentService.Setup(service => service.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{tournament.Id}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentDetailResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(4, response.AcceptedPlayers);
        CollectionAssert.AreEquivalent(new[] { "player0", "player1", "player2", "player3" },
            response.AcceptedPlayers.Select(player => player.Nickname).ToArray());
        Assert.IsTrue(response.AcceptedPlayers.All(player => player.Elo == 1200));
        Assert.HasCount(1, response.Rounds);
        Assert.AreEqual(1, response.Rounds[0].Number);
        Assert.HasCount(2, response.Rounds[0].Battles);
        foreach(var battle in tournament.Rounds[0].Battles)
        {
            var summary = response.Rounds[0].Battles.Single(item => item.Id == battle.Id);
            Assert.AreEqual(battle.PlayerA.Nickname, summary.PlayerANickname);
            Assert.AreEqual(battle.PlayerB.Nickname, summary.PlayerBNickname);
            Assert.AreEqual(battle.Winner?.Nickname, summary.WinnerNickname);
        }
    }

    [TestMethod]
    public void Should_ReturnCancelledBattleStatus_When_AnonymousVisitorConsultsBracket()
    {
        var tournament = CreateTournamentWithRound();
        Assert.IsFalse(tournament.Cancel(tournament.Enrollments).HasErrors);
        _tournamentService.Setup(service => service.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{tournament.Id}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        using var detail = JsonDocument.Parse(result.Content.ReadAsStream());
        var statuses = detail.RootElement.GetProperty("rounds")[0].GetProperty("battles")
            .EnumerateArray().Select(battle => battle.GetProperty("status").GetString()).ToArray();
        CollectionAssert.AreEquivalent(new[] { "Finished", "Cancelled" }, statuses);
    }

    [TestMethod]
    public void Should_IncludeAcceptedEnrollmentsAndOrganizerName_When_TournamentDetailIsReturned()
    {
        var tournament = CreateTournamentWithRound();
        _tournamentService.Setup(service => service.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{tournament.Id}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentDetailResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(4, response.AcceptedEnrollments);
        Assert.AreEqual("Ana Gomez", response.OrganizerName);
    }

    [TestMethod]
    public void Should_IncludeChampionNickname_When_FinishedTournamentDetailIsReturned()
    {
        var tournament = CreateTournament();
        var (champion, _) = User.Create("Luis", "Perez", "luis@mail.com", "luisp",
            "hashed-value", new DateOnly(2000, 1, 1), Role.Player);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Finished);
        typeof(Tournament).GetProperty(nameof(Tournament.Champion))!.SetValue(tournament, champion);
        _tournamentService.Setup(service => service.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{tournament.Id}");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentDetailResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("Finished", response.Status);
        Assert.AreEqual("luisp", response.ChampionNickname);
    }

    [TestMethod]
    public void Should_ReturnNullChampionNickname_When_TournamentHasNoChampion()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(service => service.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{tournament.Id}");

        using var result = client.Send(request);

        var response = JsonSerializer.Deserialize<TournamentDetailResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.IsNull(response.ChampionNickname);
    }

    private static Tournament CreateTournamentWithRound()
    {
        var tournament = CreateTournament(4);
        var players = Enumerable.Range(0, 5).Select(number =>
            User.Create("Ana", "Gomez", $"player{number}@mail.com", $"player{number}",
                "hashed-value", new DateOnly(1990, 1, 1), Role.Player).User!).ToList();
        var cancelled = Enrollment.Create(players[4], tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
        cancelled.Cancel();
        for(var index = 0; index < 4; index++)
        {
            Enrollment.Create(players[index], tournament, DateTime.UtcNow, false, index, []);
        }

        var round = tournament.GenerateRound(players.Take(4).ToList(), new EloDescendingPairing(),
            new RandomPlayerSelector(Random.Shared)).Round!;

        // El fallo llega en PR #18; este fixture representa una batalla ya resuelta.
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(round.Battles[0], BattleStatus.Finished);
        typeof(Battle).GetProperty(nameof(Battle.Winner))!.SetValue(round.Battles[0], round.Battles[0].PlayerA);
        return tournament;
    }

    [TestMethod]
    public void Should_ReturnOkWithCancelledTournament_When_AdministratorCancelsTournament()
    {
        var tournament = CreateCancelledTournament();
        _tournamentService.Setup(s => s.CancelTournament(It.IsAny<Guid>(), tournament.Id)).Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournament.Id}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Cancelled"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
        Assert.AreEqual("Cancelled", response.Status);
        _tournamentService.Verify(s => s.CancelTournament(It.IsAny<Guid>(), tournament.Id), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenIsMissingOnCancel()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Cancelled"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _tournamentService.Verify(s => s.CancelTournament(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbiddenOnCancel_When_RoleIsNotAdministrator(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Cancelled"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.CancelTournament(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_TournamentToCancelDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
        _tournamentService.Setup(s => s.CancelTournament(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Cancelled"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró el torneo." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnConflictWithError_When_TournamentToCancelIsFinishedOrCancelled()
    {
        var notification = new Notification();
        notification.AddError("Solo se puede cancelar un torneo abierto, en curso o suspendido.",
            NotificationErrorKind.Conflict);
        _tournamentService.Setup(s => s.CancelTournament(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Cancelled"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Solo se puede cancelar un torneo abierto, en curso o suspendido." },
            response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnOkWithChampion_When_OrganizerFinishesTournament()
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var championId = Guid.NewGuid();
        _tournamentService.Setup(s => s.FinishTournament(organizerId, tournamentId))
            .Returns((new FinishTournamentResponse(tournamentId, "Finished", championId, "champion"), new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(organizerId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournamentId}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Finished"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<FinishTournamentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(tournamentId, response.Id);
        Assert.AreEqual("Finished", response.Status);
        Assert.AreEqual(championId, response.ChampionId);
        Assert.AreEqual("champion", response.ChampionNickname);
        _tournamentService.Verify(s => s.FinishTournament(organizerId, tournamentId), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnBadRequestWithoutCallingService_When_TournamentPatchStatusIsUnsupported()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Open"))
        };

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _tournamentService.Verify(s => s.CancelTournament(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        _tournamentService.Verify(s => s.FinishTournament(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenIsMissingOnFinish()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Finished"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _tournamentService.Verify(s => s.FinishTournament(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbiddenOnFinish_When_RoleIsNotOrganizer(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Finished"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.FinishTournament(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedError_When_TournamentServiceRejectsFinish(NotificationErrorKind kind,
        HttpStatusCode status)
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Finish was rejected.", kind);
        _tournamentService.Setup(s => s.FinishTournament(organizerId, tournamentId))
            .Returns(((FinishTournamentResponse?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(organizerId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournamentId}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Finished"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(status, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Finish was rejected." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnEloRuleId_When_TournamentResponseIsBuilt()
    {
        var request = ValidRequest();
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(It.IsAny<Guid>(), request)).Returns((tournament, new Notification()));
        var controller = CreateController();

        var result = controller.Create(request) as ObjectResult;

        Assert.IsNotNull(result);
        var response = result.Value as TournamentResponse;
        Assert.IsNotNull(response);
        Assert.AreEqual(EloRule.StandardId, response.EloRuleId);
    }

    [TestMethod]
    public void Should_ReturnEloRuleId_When_TournamentDetailIsReturned()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = client.GetAsync($"/api/tournaments/{tournament.Id}").GetAwaiter().GetResult();

        var response = JsonSerializer.Deserialize<TournamentDetailResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(EloRule.StandardId, response.EloRuleId);
    }

    [TestMethod]
    public void Should_PassEloRuleIdToService_When_AdministratorPostsTournamentWithRule()
    {
        var ruleId = Guid.NewGuid();
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(It.IsAny<Guid>(), It.Is<CreateTournamentRequest>(r => r.EloRuleId == ruleId)))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));
        var body = new
        {
            code = "TORNEO1",
            name = "Copa FarmeORT",
            description = "Torneo de prueba con descripcion valida",
            startDate = DateTime.Now.AddDays(7),
            endDate = DateTime.Now.AddDays(21),
            capacity = 16,
            organizerId = Guid.NewGuid(),
            eloRuleId = ruleId
        };

        using var result = client.PostAsJsonAsync("/api/tournaments", body).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        _tournamentService.VerifyAll();
    }

    [TestMethod]
    public void Should_PassEloRuleIdToService_When_AdministratorPutsTournamentWithRule()
    {
        var ruleId = Guid.NewGuid();
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), tournament.Id,
                It.Is<UpdateTournamentRequest>(r => r.EloRuleId == ruleId)))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));
        var body = new
        {
            name = "Copa FarmeORT 2",
            description = "Descripcion actualizada del torneo valida",
            startDate = DateTime.Now.AddDays(10),
            endDate = DateTime.Now.AddDays(30),
            capacity = 32,
            organizerId = Guid.NewGuid(),
            eloRuleId = ruleId
        };

        using var result = client.PutAsJsonAsync($"/api/tournaments/{tournament.Id}", body).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.VerifyAll();
    }

    private static Tournament CreateTournamentWithStatus(TournamentStatus status)
    {
        var tournament = CreateTournament();
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);
        return tournament;
    }

    [TestMethod]
    public void Should_ReturnOkWithSuspendedTournament_When_OrganizerSuspendsTournament()
    {
        var organizerId = Guid.NewGuid();
        var tournament = CreateTournamentWithStatus(TournamentStatus.Suspended);
        const string reason = "Corte de luz en el estadio";
        _tournamentService.Setup(s => s.SuspendTournament(organizerId, tournament.Id, reason))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(organizerId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournament.Id}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Suspended", reason))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
        Assert.AreEqual("Suspended", response.Status);
        _tournamentService.Verify(s => s.SuspendTournament(organizerId, tournament.Id, reason), Times.Once);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbiddenOnSuspend_When_RoleIsNotOrganizer(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Suspended", "Corte de luz en el estadio"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.SuspendTournament(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string?>()),
            Times.Never);
    }

    [TestMethod]
    public void Should_ReturnOkWithInProgressTournament_When_OrganizerResumesTournament()
    {
        var organizerId = Guid.NewGuid();
        var tournament = CreateTournamentWithStatus(TournamentStatus.InProgress);
        _tournamentService.Setup(s => s.ResumeTournament(organizerId, tournament.Id))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(organizerId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournament.Id}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("InProgress"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("InProgress", response.Status);
        _tournamentService.Verify(s => s.ResumeTournament(organizerId, tournament.Id), Times.Once);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnForbiddenOnResume_When_RoleIsNotOrganizer(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("InProgress"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.ResumeTournament(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnSuspensionReason_When_SuspendedTournamentDetailIsReturned()
    {
        var tournament = CreateTournamentWithStatus(TournamentStatus.Suspended);
        typeof(Tournament).GetProperty(nameof(Tournament.SuspensionReason))!
            .SetValue(tournament, "Corte de luz en el estadio");
        _tournamentService.Setup(s => s.GetTournament(tournament.Id, false))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = client.GetAsync($"/api/tournaments/{tournament.Id}").GetAwaiter().GetResult();

        var response = JsonSerializer.Deserialize<TournamentDetailResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("Suspended", response.Status);
        Assert.AreEqual("Corte de luz en el estadio", response.SuspensionReason);
    }

    [TestMethod]
    [DataRow("Suspended", NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow("Suspended", NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow("Suspended", NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow("Suspended", NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    [DataRow("InProgress", NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow("InProgress", NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow("InProgress", NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedError_When_TournamentServiceRejectsSuspensionOrResume(string status,
        NotificationErrorKind kind, HttpStatusCode expected)
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Status change was rejected.", kind);
        _tournamentService.Setup(s => s.SuspendTournament(organizerId, tournamentId, It.IsAny<string?>()))
            .Returns(((Tournament?)null, notification));
        _tournamentService.Setup(s => s.ResumeTournament(organizerId, tournamentId))
            .Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(organizerId, Role.Organizer));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournamentId}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest(status, "corto"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(expected, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Status change was rejected." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenIsMissingOnSuspend()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Suspended", "Corte de luz en el estadio"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _tournamentService.Verify(s => s.SuspendTournament(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string?>()),
            Times.Never);
    }

    [TestMethod]
    public void Should_PassAdministratorAsActor_When_AdministratorCreatesTournament()
    {
        var administratorId = Guid.NewGuid();
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(administratorId, It.IsAny<CreateTournamentRequest>()))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(administratorId, Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/tournaments", ValidRequest()).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        _tournamentService.Verify(s => s.CreateTournament(administratorId, It.IsAny<CreateTournamentRequest>()),
            Times.Once);
    }

    [TestMethod]
    public void Should_PassAdministratorAsActor_When_AdministratorUpdatesTournament()
    {
        var administratorId = Guid.NewGuid();
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.UpdateTournament(administratorId, tournament.Id,
                It.IsAny<UpdateTournamentRequest>()))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(administratorId, Role.Administrator));
        var body = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, Guid.NewGuid());

        using var result = client.PutAsJsonAsync($"/api/tournaments/{tournament.Id}", body).GetAwaiter().GetResult();

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.UpdateTournament(administratorId, tournament.Id,
            It.IsAny<UpdateTournamentRequest>()), Times.Once);
    }

    [TestMethod]
    public void Should_PassAdministratorAsActor_When_AdministratorCancelsTournament()
    {
        var administratorId = Guid.NewGuid();
        var tournament = CreateCancelledTournament();
        _tournamentService.Setup(s => s.CancelTournament(administratorId, tournament.Id))
            .Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(administratorId, Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Patch, $"/api/tournaments/{tournament.Id}")
        {
            Content = JsonContent.Create(new ChangeTournamentStatusRequest("Cancelled"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.CancelTournament(administratorId, tournament.Id), Times.Once);
    }
}
#pragma warning restore CA1506

[TestClass]
public class FinishTournamentTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IAuditRepository> _auditRepository = new();

    private WebApplication CreateComposedApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddFarmeOrtServices(
            "Server=localhost;Database=FinishTournamentTests;Integrated Security=True;TrustServerCertificate=True",
            JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_tournamentRepository.Object);
        builder.Services.AddSingleton(_enrollmentRepository.Object);
        builder.Services.AddSingleton(_userRepository.Object);
        builder.Services.AddSingleton(_auditRepository.Object);
        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private void VerifyFinishWasAudited(Tournament tournament, string description)
    {
        _auditRepository.Verify(repository => repository.Stage(It.Is<AuditEntry>(entry =>
            entry.Entity == AuditedEntity.Tournament && entry.EntityId == tournament.Id
            && entry.UserId == tournament.Organizer.Id && entry.UserNickname == "organizer"
            && entry.Description == description)), Times.Once);
    }

    private (Tournament Tournament, Enrollment Champion) GivenTournamentReadyToFinish()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "organizer@mail.com", "organizer",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer!, EloRule.StandardId);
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
        _userRepository.Setup(repository => repository.GetById(tournament.Organizer.Id)).Returns(tournament.Organizer);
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
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(tournament.Organizer.Id, Role.Organizer));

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
        VerifyFinishWasAudited(tournament, $"Tournament finished. Champion: {champion.Player.Nickname}.");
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
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(actorId, Role.Organizer));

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
