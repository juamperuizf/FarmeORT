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
using WebApi.Filters;

namespace TestAPI;

[TestClass]
public class AuthControllerTests
{
    private readonly Mock<IUserService> _userService = new(MockBehavior.Strict);
    private readonly Mock<IAuthService> _authService = new(MockBehavior.Strict);

    private static RegisterUserRequest ValidRequest()
    {
        return new RegisterUserRequest("Bruno", "Perez", "bruno@mail.com", "brunop",
            "StrongPassword#123", new DateOnly(2005, 3, 15));
    }

    private static User CreatePlayer()
    {
        var (user, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(user);
        return user;
    }

    private AuthController CreateController()
    {
        return new AuthController(_userService.Object, _authService.Object);
    }

    private WebApplication CreateApplication(ILogger<ExceptionFilter>? exceptionLogger = null)
    {
        _authService.Setup(service => service.IsCurrentUser(It.IsAny<Guid>(), It.IsAny<Role>())).Returns(true);
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(AuthController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        builder.Services.AddSingleton(_userService.Object);
        builder.Services.AddSingleton(_authService.Object);
        if(exceptionLogger is not null)
        {
            builder.Services.AddSingleton(exceptionLogger);
        }

        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnCreated_When_PostingToPlayers()
    {
        var player = CreatePlayer();
        _userService.Setup(s => s.RegisterUser(It.IsAny<RegisterUserRequest>()))
            .Returns((player, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/players")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        var response = JsonSerializer.Deserialize<PlayerResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(player.Id, response.Id);
    }

    [TestMethod]
    public void Should_ReturnLastName_When_RegisteringPlayer()
    {
        var player = CreatePlayer();
        _userService.Setup(service => service.RegisterUser(It.Is<RegisterUserRequest>(request =>
                request.Name == "Bruno" && request.LastName == "Perez" && request.Email == "bruno@mail.com"
                && request.Nickname == "brunop" && request.Password == "StrongPassword#123"
                && request.BirthDate == new DateOnly(2005, 3, 15))))
            .Returns((player, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/players")
        {
            Content = JsonContent.Create(ValidRequest())
        };

        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        using var response = JsonDocument.Parse(result.Content.ReadAsStream());
        Assert.IsTrue(response.RootElement.TryGetProperty("lastName", out var lastName));
        Assert.AreEqual(player.Surname, lastName.GetString());
        Assert.IsFalse(response.RootElement.TryGetProperty("surname", out _));
        _userService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnCreated_When_RegisteringPlayerWithLastNameAndBirthDate()
    {
        var player = CreatePlayer();
        _userService.Setup(service => service.RegisterUser(It.Is<RegisterUserRequest>(request =>
                request.Name == "Bruno" && request.LastName == "Perez" && request.Email == "bruno@mail.com"
                && request.Nickname == "brunop" && request.Password == "StrongPassword#123"
                && request.BirthDate == new DateOnly(2005, 3, 15))))
            .Returns((player, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/players")
        {
            Content = JsonContent.Create(new
            {
                name = "Bruno",
                lastName = "Perez",
                email = "bruno@mail.com",
                nickname = "brunop",
                password = "StrongPassword#123",
                birthDate = "2005-03-15"
            })
        };

        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        var response = JsonSerializer.Deserialize<PlayerResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(player.Id, response.Id);
        _userService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnGenericInternalServerError_When_RegisterServiceThrows()
    {
        _userService.Setup(s => s.RegisterUser(It.IsAny<RegisterUserRequest>()))
            .Throws(new InvalidOperationException("Password=internal-secret"));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/players")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.InternalServerError, result.StatusCode);
        Assert.AreEqual("application/json", result.Content.Headers.ContentType?.MediaType);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Ocurrió un error inesperado." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_LogUnexpectedFailureWithoutSensitiveDetails_When_RegisterServiceThrows()
    {
        var exceptionLogger = new Mock<ILogger<ExceptionFilter>>();
        _userService.Setup(s => s.RegisterUser(It.IsAny<RegisterUserRequest>()))
            .Throws(new InvalidOperationException("Password=internal-secret"));
        using var app = CreateApplication(exceptionLogger.Object);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/players")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.InternalServerError, result.StatusCode);
        var log = exceptionLogger.Invocations.Single(invocation => invocation.Method.Name == nameof(ILogger.Log));
        Assert.AreEqual(LogLevel.Error, log.Arguments[0]);
        var message = log.Arguments[2]?.ToString();
        Assert.IsNotNull(message);
        StringAssert.Contains(message, nameof(InvalidOperationException));
        Assert.DoesNotContain("Password=internal-secret", message);
        Assert.IsNull(log.Arguments[3]);
    }

    [TestMethod]
    public void Should_ReturnConflict_When_RegisterEmailAlreadyExists()
    {
        var notification = new Notification();
        notification.AddError("El correo electrónico ya está registrado.", NotificationErrorKind.Conflict);
        _userService.Setup(s => s.RegisterUser(It.IsAny<RegisterUserRequest>()))
            .Returns(((User?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/players")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "El correo electrónico ya está registrado." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnBadRequest_When_RegistrationHasValidationAndConflictErrors()
    {
        var notification = new Notification();
        notification.AddError("El correo electrónico ya está registrado.", NotificationErrorKind.Conflict);
        notification.AddError("Password is too short.");
        _userService.Setup(s => s.RegisterUser(It.IsAny<RegisterUserRequest>()))
            .Returns(((User?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/players")
        {
            Content = JsonContent.Create(ValidRequest())
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "El correo electrónico ya está registrado.", "Password is too short." },
            response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnCreatedWithPlayerData_When_RegistrationSucceeds()
    {
        var request = ValidRequest();
        var player = CreatePlayer();
        _userService.Setup(s => s.RegisterUser(request)).Returns((player, new Notification()));
        var controller = CreateController();

        var result = controller.Register(request) as ObjectResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(StatusCodes.Status201Created, result.StatusCode);
        var response = result.Value as PlayerResponse;
        Assert.IsNotNull(response);
        Assert.AreEqual(player.Id, response.Id);
        Assert.AreEqual("brunop", response.Nickname);
        Assert.AreEqual(1200, response.Elo);
    }

    [TestMethod]
    public void Should_ReturnBadRequestWithErrors_When_RegistrationHasValidationErrors()
    {
        var request = ValidRequest();
        var notification = new Notification();
        notification.AddError("La contraseña no puede ser nula ni vacía.");
        _userService.Setup(s => s.RegisterUser(request)).Returns(((User?)null, notification));
        var controller = CreateController();

        var result = controller.Register(request) as BadRequestObjectResult;

        Assert.IsNotNull(result);
        var response = result.Value as ErrorResponse;
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "La contraseña no puede ser nula ni vacía." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnOkWithToken_When_PostingToAuthLoginWithValidCredentials()
    {
        var loginResponse = new LoginResponse("token-value", Guid.NewGuid(), "Player");
        _authService.Setup(s => s.Login(It.IsAny<LoginRequest>()))
            .Returns((loginResponse, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest("bruno@mail.com", "StrongPassword#123"))
        };
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<LoginResponse>(result.Content.ReadAsStream(), JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("token-value", response.Token);
    }

    [TestMethod]
    public void Should_ReturnOkWithToken_When_CredentialsAreValid()
    {
        var request = new LoginRequest("bruno@mail.com", "StrongPassword#123");
        var loginResponse = new LoginResponse("token-value", Guid.NewGuid(), "Player");
        _authService.Setup(s => s.Login(request)).Returns((loginResponse, new Notification()));
        var controller = CreateController();

        var result = controller.Login(request) as OkObjectResult;

        Assert.IsNotNull(result);
        var response = result.Value as LoginResponse;
        Assert.IsNotNull(response);
        Assert.AreEqual("token-value", response.Token);
    }

    [TestMethod]
    public void Should_ReturnBadRequestWithErrors_When_LoginRequestIsInvalid()
    {
        var request = new LoginRequest(string.Empty, string.Empty);
        var notification = new Notification();
        notification.AddError("El correo electrónico no puede ser nulo ni vacío.");
        _authService.Setup(s => s.Login(request)).Returns(((LoginResponse?)null, notification));
        var controller = CreateController();

        var result = controller.Login(request) as BadRequestObjectResult;

        Assert.IsNotNull(result);
        var response = result.Value as ErrorResponse;
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "El correo electrónico no puede ser nulo ni vacío." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_CredentialsAreInvalid()
    {
        var request = new LoginRequest("bruno@mail.com", "WrongPassword#123");
        var notification = new Notification();
        notification.AddError("Credenciales inválidas.", NotificationErrorKind.AuthenticationFailed);
        _authService.Setup(s => s.Login(request)).Returns(((LoginResponse?)null, notification));
        var controller = CreateController();

        var result = controller.Login(request);

        Assert.IsInstanceOfType<UnauthorizedResult>(result);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnNoContent_When_PostingToAuthLogoutWithValidToken(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(Guid.NewGuid(), role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_PostingToAuthLogoutWithoutToken()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
    }
}
