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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Models;
using Moq;
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class TournamentsControllerTests
{
    private readonly Mock<ITournamentService> _tournamentService = new();

    private static CreateTournamentRequest ValidRequest()
    {
        return new CreateTournamentRequest("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, Guid.NewGuid());
    }

    private static Tournament CreateTournament()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16,
            organizer);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    private static string TokenFor(Role role)
    {
        return new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(Guid.NewGuid(), role);
    }

    private TournamentsController CreateController()
    {
        return new TournamentsController(_tournamentService.Object);
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_tournamentService.Object);

        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public async Task Should_ReturnCreated_When_AdministratorPostsValidTournament()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(It.IsAny<CreateTournamentRequest>()))
            .ReturnsAsync((tournament, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PostAsJsonAsync("/api/tournaments", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<TournamentResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_TokenIsMissing()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.PostAsJsonAsync("/api/tournaments", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _tournamentService.Verify(s => s.CreateTournament(It.IsAny<CreateTournamentRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public async Task Should_ReturnForbidden_When_RoleIsNotAdministrator(Role role)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = await client.PostAsJsonAsync("/api/tournaments", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.CreateTournament(It.IsAny<CreateTournamentRequest>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnCreatedWithTournamentData_When_CreationSucceeds()
    {
        var request = ValidRequest();
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(request)).ReturnsAsync((tournament, new Notification()));
        var controller = CreateController();

        var result = await controller.Create(request) as ObjectResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(StatusCodes.Status201Created, result.StatusCode);
        var response = result.Value as TournamentResponse;
        Assert.IsNotNull(response);
        Assert.AreEqual("TORNEO1", response.Code);
        Assert.AreEqual("Open", response.Status);
    }

    [TestMethod]
    public async Task Should_ReturnConflict_When_TournamentCodeAlreadyExists()
    {
        var request = ValidRequest();
        var notification = new Notification();
        notification.AddError("Code is already registered.", NotificationErrorKind.Conflict);
        _tournamentService.Setup(s => s.CreateTournament(request)).ReturnsAsync(((Tournament?)null, notification));
        var controller = CreateController();

        var result = await controller.Create(request) as ConflictObjectResult;

        Assert.IsNotNull(result);
        var response = result.Value as ErrorResponse;
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Code is already registered." }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnOkWithTournaments_When_AnonymousGetsTournaments()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), false))
            .ReturnsAsync([tournament]);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync("/api/tournaments");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<List<TournamentResponse>>();
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(tournament.Id, response[0].Id);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public async Task Should_PassIsAuthenticatedTrue_When_TokenIsPresentOnGetTournaments(Role role)
    {
        _tournamentService.Setup(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), It.IsAny<bool>()))
            .ReturnsAsync([]);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = await client.GetAsync("/api/tournaments");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), true), Times.Once);
    }

    [TestMethod]
    public async Task Should_PassQueryFiltersToService_When_GettingTournamentsWithQueryString()
    {
        _tournamentService.Setup(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), It.IsAny<bool>()))
            .ReturnsAsync([]);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync(
            "/api/tournaments?status=Open&dateFrom=2026-10-01&dateTo=2026-10-31&name=copa");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournaments(It.Is<GetTournamentsQuery>(q =>
            q.Status == "Open" && q.DateFrom == new DateTime(2026, 10, 1) && q.DateTo == new DateTime(2026, 10, 31)
            && q.Name == "copa"), false), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnBadRequest_When_StatusFilterIsInvalid_AndNotCallService()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync("/api/tournaments?status=NotAStatus");

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), It.IsAny<bool>()),
            Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnOkWithTournament_When_TournamentExists()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.GetTournament(tournament.Id, false))
            .ReturnsAsync((tournament, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync($"/api/tournaments/{tournament.Id}");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<TournamentDetailResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
        Assert.AreEqual("TORNEO1", response.Code);
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundWithError_When_TournamentDoesNotExist()
    {
        var id = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
        _tournamentService.Setup(s => s.GetTournament(id, false)).ReturnsAsync(((Tournament?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync($"/api/tournaments/{id}");

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Tournament was not found." }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_TournamentIdIsNotAGuid()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync("/api/tournaments/not-a-guid");

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournament(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);
    }

    private static UpdateTournamentRequest ValidUpdateRequest()
    {
        return new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, Guid.NewGuid());
    }

    [TestMethod]
    public async Task Should_ReturnOkWithUpdatedTournament_When_AdministratorPutsValidTournament()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.UpdateTournament(tournament.Id, It.IsAny<UpdateTournamentRequest>()))
            .ReturnsAsync((tournament, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/tournaments/{tournament.Id}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<TournamentResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
        Assert.AreEqual("TORNEO1", response.Code);
    }

    [TestMethod]
    public async Task Should_PassRequestToService_When_AdministratorPutsTournament()
    {
        var tournament = CreateTournament();
        var organizerId = Guid.NewGuid();
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            new DateTime(2030, 5, 1), new DateTime(2030, 6, 1), 32, organizerId);
        _tournamentService.Setup(s => s.UpdateTournament(tournament.Id, It.IsAny<UpdateTournamentRequest>()))
            .ReturnsAsync((tournament, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/tournaments/{tournament.Id}", request);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.UpdateTournament(tournament.Id, It.Is<UpdateTournamentRequest>(r =>
            r.Name == "Copa FarmeORT 2"
            && r.Description == "Descripcion actualizada del torneo valida"
            && r.StartDate == new DateTime(2030, 5, 1)
            && r.EndDate == new DateTime(2030, 6, 1)
            && r.Capacity == 32
            && r.OrganizerId == organizerId)), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnBadRequest_When_TournamentServiceReturnsNotificationOnUpdate()
    {
        var notification = new Notification();
        notification.AddError("Capacity must be a power of two between 4 and 64.");
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
            .ReturnsAsync(((Tournament?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Capacity must be a power of two between 4 and 64." },
            response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundWithError_When_TournamentToUpdateDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
            .ReturnsAsync(((Tournament?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Tournament was not found." }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnConflictWithError_When_TournamentToUpdateIsNotOpen()
    {
        var notification = new Notification();
        notification.AddError("Only an open tournament can be modified.", NotificationErrorKind.Conflict);
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
            .ReturnsAsync(((Tournament?)null, notification));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = await client.PutAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Only an open tournament can be modified." }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnUnauthorized_When_TokenIsMissingOnUpdate()
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.PutAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _tournamentService.Verify(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()),
            Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public async Task Should_ReturnForbiddenOnUpdate_When_RoleIsNotAdministrator(Role role)
    {
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = await client.PutAsJsonAsync($"/api/tournaments/{Guid.NewGuid()}", ValidUpdateRequest());

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()),
            Times.Never);
    }

    [TestMethod]
    public async Task Should_PassRequiredSkillIdToService_When_GettingTournamentsWithRequiredSkillId()
    {
        var skillId = Guid.NewGuid();
        _tournamentService.Setup(s => s.GetTournaments(It.IsAny<GetTournamentsQuery>(), It.IsAny<bool>()))
            .ReturnsAsync([]);
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync($"/api/tournaments?requiredSkillId={skillId}");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _tournamentService.Verify(s => s.GetTournaments(It.Is<GetTournamentsQuery>(q =>
            q.RequiredSkillId == skillId), false), Times.Once);
    }

    [TestMethod]
    public async Task Should_IncludeRequiredSkills_When_TournamentDetailIsReturned()
    {
        var tournament = CreateTournament();
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        tournament.AddRequiredSkill(skill, []);
        _tournamentService.Setup(s => s.GetTournament(tournament.Id, false))
            .ReturnsAsync((tournament, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.GetAsync($"/api/tournaments/{tournament.Id}");

        var response = await result.Content.ReadFromJsonAsync<TournamentDetailResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual("SIXSEVEN", response.RequiredSkills.Single().Code);
    }
}
