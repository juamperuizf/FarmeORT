using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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
using Microsoft.Extensions.Hosting;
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

    private static Tournament CreateCancelledTournament()
    {
        var tournament = CreateTournament();
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Cancelled);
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
    public void Should_ReturnCreated_When_AdministratorPostsValidTournament()
    {
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(It.IsAny<CreateTournamentRequest>()))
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
        _tournamentService.Verify(s => s.CreateTournament(It.IsAny<CreateTournamentRequest>()), Times.Never);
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
        _tournamentService.Verify(s => s.CreateTournament(It.IsAny<CreateTournamentRequest>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnCreatedWithTournamentData_When_CreationSucceeds()
    {
        var request = ValidRequest();
        var tournament = CreateTournament();
        _tournamentService.Setup(s => s.CreateTournament(request)).Returns((tournament, new Notification()));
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
        notification.AddError("Code is already registered.", NotificationErrorKind.Conflict);
        _tournamentService.Setup(s => s.CreateTournament(request)).Returns(((Tournament?)null, notification));
        var controller = CreateController();

        var result = controller.Create(request) as ConflictObjectResult;

        Assert.IsNotNull(result);
        var response = result.Value as ErrorResponse;
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Code is already registered." }, response.Errors.ToArray());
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
        notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
        _tournamentService.Setup(s => s.GetTournament(id, false)).Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/tournaments/{id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Tournament was not found." }, response.Errors.ToArray());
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
        _tournamentService.Setup(s => s.UpdateTournament(tournament.Id, It.IsAny<UpdateTournamentRequest>()))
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
        _tournamentService.Setup(s => s.UpdateTournament(tournament.Id, It.IsAny<UpdateTournamentRequest>()))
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
        _tournamentService.Verify(s => s.UpdateTournament(tournament.Id, It.Is<UpdateTournamentRequest>(r =>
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
        notification.AddError("Capacity must be a power of two between 4 and 64.");
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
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
        CollectionAssert.AreEqual(new[] { "Capacity must be a power of two between 4 and 64." },
            response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_TournamentToUpdateDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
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
        CollectionAssert.AreEqual(new[] { "Tournament was not found." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnConflictWithError_When_TournamentToUpdateIsNotOpen()
    {
        var notification = new Notification();
        notification.AddError("Only an open tournament can be modified.", NotificationErrorKind.Conflict);
        _tournamentService.Setup(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()))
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
        CollectionAssert.AreEqual(new[] { "Only an open tournament can be modified." }, response.Errors.ToArray());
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
        _tournamentService.Verify(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()),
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
        _tournamentService.Verify(s => s.UpdateTournament(It.IsAny<Guid>(), It.IsAny<UpdateTournamentRequest>()),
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
    public void Should_ReturnOkWithCancelledTournament_When_AdministratorCancelsTournament()
    {
        var tournament = CreateCancelledTournament();
        _tournamentService.Setup(s => s.CancelTournament(tournament.Id)).Returns((tournament, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{tournament.Id}/cancel");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<TournamentResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
        Assert.AreEqual("Cancelled", response.Status);
        _tournamentService.Verify(s => s.CancelTournament(tournament.Id), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_TokenIsMissingOnCancel()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/cancel");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _tournamentService.Verify(s => s.CancelTournament(It.IsAny<Guid>()), Times.Never);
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

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/cancel");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _tournamentService.Verify(s => s.CancelTournament(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_TournamentToCancelDoesNotExist()
    {
        var notification = new Notification();
        notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
        _tournamentService.Setup(s => s.CancelTournament(It.IsAny<Guid>()))
            .Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/cancel");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Tournament was not found." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnConflictWithError_When_TournamentToCancelIsFinishedOrCancelled()
    {
        var notification = new Notification();
        notification.AddError("Only an open or in progress tournament can be cancelled.", NotificationErrorKind.Conflict);
        _tournamentService.Setup(s => s.CancelTournament(It.IsAny<Guid>()))
            .Returns(((Tournament?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/cancel");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Only an open or in progress tournament can be cancelled." },
            response.Errors.ToArray());
    }
}
