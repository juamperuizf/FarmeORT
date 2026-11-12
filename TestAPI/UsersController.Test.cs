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
public class UsersControllerTests
{
    private readonly Mock<IUserService> _userService = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IBattleRepository> _battleRepository = new();

    private static User CreateUser(string nickname = "ana", Role role = Role.Player)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(1990, 5, 20), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static HttpResponseMessage PutUser(HttpClient client, Guid id, string nickname, string role)
    {
        return client.PutAsJsonAsync($"/api/users/{id}", new
        {
            name = "Ana",
            lastName = "Gomez",
            email = $"{nickname}@mail.com",
            nickname,
            birthDate = "1990-05-20",
            role,
        }).Result;
    }

    private static User CreateUserWithElo(string nickname, Role role, int elo)
    {
        var user = CreateUser(nickname, role);
        typeof(User).GetProperty(nameof(User.Elo))!.SetValue(user, elo);
        return user;
    }

    private static string TokenFor(Role role)
    {
        return TokenFor(Guid.NewGuid(), role);
    }

    private static string TokenFor(Guid userId, Role role)
    {
        return new JwtTokenGenerator(JwtTestHelper.SigningKey).GenerateToken(userId, role);
    }

    private WebApplication CreateApplication(bool realServices = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(UsersController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(JwtTestHelper.SigningKey);
        if(realServices)
        {
            builder.Services.AddFarmeOrtServices("Server=localhost;Database=UserTests;Integrated Security=True;TrustServerCertificate=True",
                JwtTestHelper.SigningKey);
            builder.Services.AddSingleton(_userRepository.Object);
            builder.Services.AddSingleton(_enrollmentRepository.Object);
            builder.Services.AddSingleton(_tournamentRepository.Object);
            builder.Services.AddSingleton(_battleRepository.Object);
        }
        else
        {
            builder.Services.AddSingleton(_userService.Object);
        }

        JwtTestHelper.AllowCurrentUsers(builder.Services);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnOkWithUsers_When_AdministratorGetsUsers()
    {
        var user = CreateUser();
        _userService.Setup(service => service.GetUsers(It.IsAny<GetUsersQuery>())).Returns([user]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<List<UserResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(user.Id, response[0].Id);
        Assert.AreEqual("Ana", response[0].Name);
        Assert.AreEqual("Gomez", response[0].LastName);
        Assert.AreEqual("ana@mail.com", response[0].Email);
        Assert.AreEqual("ana", response[0].Nickname);
        Assert.AreEqual(new DateOnly(1990, 5, 20), response[0].BirthDate);
        Assert.AreEqual("Player", response[0].Role);
        Assert.AreEqual(user.Elo, response[0].Elo);
    }

    [TestMethod]
    [DataRow("/api/users")]
    public void Should_ReturnUnauthorized_When_GettingUsersWithoutToken(string route)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, route);
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _userService.Verify(service => service.GetUsers(It.IsAny<GetUsersQuery>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player, "/api/users")]
    [DataRow(Role.Organizer, "/api/users")]
    public void Should_ReturnForbidden_When_CallerIsNotAdministrator(Role role, string route)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, route);
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _userService.Verify(service => service.GetUsers(It.IsAny<GetUsersQuery>()), Times.Never);
    }

    [TestMethod]
    public void Should_PassQueryFiltersToService_When_GettingUsersWithQueryString()
    {
        _userService.Setup(service => service.GetUsers(It.IsAny<GetUsersQuery>())).Returns([]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/users?name=an&lastName=gom&nickname=ana");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        _userService.Verify(service => service.GetUsers(It.Is<GetUsersQuery>(query =>
            query.Name == "an" && query.LastName == "gom" && query.Nickname == "ana")), Times.Once);
    }

    [TestMethod]
    public void Should_PassRoleFilterToService_When_GettingUsersWithRoleQueryString()
    {
        var organizer = CreateUser("organizer", Role.Organizer);
        _userService.Setup(service => service.GetUsers(It.Is<GetUsersQuery>(query =>
            query.Role == "Organizer" && query.Name == null && query.LastName == null
            && query.Nickname == null))).Returns([organizer]);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, "/api/users?role=Organizer");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var users = JsonSerializer.Deserialize<List<UserResponse>>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(users);
        Assert.AreEqual(organizer.Id, users.Single().Id);
        _userService.VerifyAll();
    }

    [TestMethod]
    [DataRow("Hacker")]
    [DataRow("99")]
    public void Should_ReturnBadRequestWithoutCallingService_When_RoleQueryStringIsNotARole(string role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/users?role={role}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
        using var body = JsonDocument.Parse(result.Content.ReadAsStream());
        Assert.IsTrue(body.RootElement.GetProperty("errors").TryGetProperty("role", out _));
        _userService.Verify(service => service.GetUsers(It.IsAny<GetUsersQuery>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnOkWithUser_When_AdministratorGetsExistingUser()
    {
        var user = CreateUser("organizer", Role.Organizer);
        _userService.Setup(service => service.GetUser(user.Id)).Returns((user, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/users/{user.Id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<UserResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(user.Id, response.Id);
        Assert.AreEqual("organizer", response.Nickname);
        Assert.AreEqual("Organizer", response.Role);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithError_When_UserDoesNotExist()
    {
        var id = Guid.NewGuid();
        var notification = new Notification();
        notification.AddError("No se encontró el usuario.", NotificationErrorKind.NotFound);
        _userService.Setup(service => service.GetUser(id)).Returns(((User?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/users/{id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró el usuario." }, response.Errors.ToArray());
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbiddenWithoutCallingService_When_NonAdministratorGetsUserById(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/users/{Guid.NewGuid()}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _userService.Verify(service => service.GetUser(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUnauthorizedWithoutCallingService_When_GettingUserByIdWithoutToken()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/users/{Guid.NewGuid()}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _userService.Verify(service => service.GetUser(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnOkWithFilteredUsers_When_UsersDependenciesAreComposed()
    {
        var user = CreateUser("organizer", Role.Organizer);
        _userRepository.Setup(repository => repository.GetAll(It.Is<UserFilter>(filter =>
            filter.Name == "an" && filter.LastName == null && filter.Nickname == "org"))).Returns([user]);
        _userRepository.Setup(repository => repository.GetById(user.Id)).Returns(user);
        using var app = CreateApplication(true);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var listMessage = new HttpRequestMessage(HttpMethod.Get, "/api/users?name=an&nickname=org");
        using var listResult = client.Send(listMessage);
        using var detailMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/users/{user.Id}");
        using var detailResult = client.Send(detailMessage);

        Assert.AreEqual(HttpStatusCode.OK, listResult.StatusCode);
        var list = JsonSerializer.Deserialize<List<UserResponse>>(listResult.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(list);
        Assert.AreEqual(user.Id, list.Single().Id);
        Assert.AreEqual(HttpStatusCode.OK, detailResult.StatusCode);
        var detail = JsonSerializer.Deserialize<UserResponse>(detailResult.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(detail);
        Assert.AreEqual("Organizer", detail.Role);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Should_ReturnCreatedWithLocation_When_AdministratorCreatesUser(Role role)
    {
        var user = CreateUser("newuser", role);
        _userService.Setup(service => service.CreateUser(It.IsAny<CreateUserRequest>()))
            .Returns((user, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/users", new
        {
            name = "Ana",
            lastName = "Gomez",
            email = "newuser@mail.com",
            nickname = "newuser",
            password = "StrongPassword#123",
            birthDate = "1990-05-20",
            role = role.ToString(),
        }).Result;

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.AreEqual($"/api/users/{user.Id}", result.Headers.Location!.OriginalString);
        var response = JsonSerializer.Deserialize<UserResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(user.Id, response.Id);
        Assert.AreEqual(role.ToString(), response.Role);
        Assert.AreEqual(1200, response.Elo);
        _userService.Verify(service => service.CreateUser(It.Is<CreateUserRequest>(request =>
            request.Name == "Ana" && request.LastName == "Gomez" && request.Email == "newuser@mail.com"
            && request.Nickname == "newuser" && request.Password == "StrongPassword#123"
            && request.BirthDate == new DateOnly(1990, 5, 20) && request.Role == role.ToString())), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnUnauthorizedWithoutCallingService_When_CreatingUserWithoutToken()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = client.PostAsJsonAsync("/api/users", new { name = "Ana" }).Result;

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _userService.Verify(service => service.CreateUser(It.IsAny<CreateUserRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbiddenWithoutCallingService_When_NonAdministratorCreatesUser(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = client.PostAsJsonAsync("/api/users", new { name = "Ana" }).Result;

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _userService.Verify(service => service.CreateUser(It.IsAny<CreateUserRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedError_When_UserServiceRejectsCreation(NotificationErrorKind kind,
        HttpStatusCode status)
    {
        var notification = new Notification();
        notification.AddError("User creation was rejected.", kind);
        _userService.Setup(service => service.CreateUser(It.IsAny<CreateUserRequest>()))
            .Returns(((User?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/users", new
        {
            name = "Ana",
            lastName = "Gomez",
            email = "newuser@mail.com",
            nickname = "newuser",
            password = "StrongPassword#123",
            birthDate = "1990-05-20",
            role = "Player",
        }).Result;

        Assert.AreEqual(status, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "User creation was rejected." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_CreateOrganizerWithHashedPassword_When_CreateUserDependenciesAreComposed()
    {
        User? added = null;
        _userRepository.Setup(repository => repository.Add(It.IsAny<User>())).Callback<User>(user => added = user);
        using var app = CreateApplication(true);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/users", new
        {
            name = "Ana",
            lastName = "Gomez",
            email = "organizer@mail.com",
            nickname = "organizer",
            password = "StrongPassword#123",
            birthDate = "1990-05-20",
            role = "Organizer",
        }).Result;

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        Assert.IsNotNull(added);
        Assert.AreEqual(Role.Organizer, added.Role);
        Assert.AreNotEqual("StrongPassword#123", added.PasswordHash);
        Assert.AreEqual($"/api/users/{added.Id}", result.Headers.Location!.OriginalString);
        var response = JsonSerializer.Deserialize<UserResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("Organizer", response.Role);
        Assert.AreEqual("organizer", response.Nickname);
        Assert.IsFalse(result.Content.ReadAsStringAsync().Result.Contains("PasswordHash", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    [DataRow("Hacker", "organizer@mail.com", false, HttpStatusCode.BadRequest)]
    [DataRow("Organizer", "organizer@mail.com", true, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedStatusWithoutSaving_When_ComposedCreationIsRejected(string role, string email,
        bool emailExists, HttpStatusCode status)
    {
        _userRepository.Setup(repository => repository.ExistsByEmail(email)).Returns(emailExists);
        using var app = CreateApplication(true);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.PostAsJsonAsync("/api/users", new
        {
            name = "Ana",
            lastName = "Gomez",
            email,
            nickname = "organizer",
            password = "StrongPassword#123",
            birthDate = "1990-05-20",
            role,
        }).Result;

        Assert.AreEqual(status, result.StatusCode);
        _userRepository.Verify(repository => repository.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnOkWithUpdatedUser_When_AdministratorUpdatesUser()
    {
        var administratorId = Guid.NewGuid();
        var user = CreateUser("updated", Role.Organizer);
        _userService.Setup(service => service.UpdateUser(administratorId, user.Id, It.IsAny<UpdateUserRequest>()))
            .Returns((user, new Notification()));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(administratorId, Role.Administrator));

        using var result = client.PutAsJsonAsync($"/api/users/{user.Id}", new
        {
            name = "Ana",
            lastName = "Gomez",
            email = "updated@mail.com",
            nickname = "updated",
            birthDate = "1990-05-20",
            role = "Organizer",
        }).Result;

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<UserResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual(user.Id, response.Id);
        Assert.AreEqual("Organizer", response.Role);
        Assert.AreEqual("updated", response.Nickname);
        _userService.Verify(service => service.UpdateUser(administratorId, user.Id, It.Is<UpdateUserRequest>(request =>
            request.Name == "Ana" && request.LastName == "Gomez" && request.Email == "updated@mail.com"
            && request.Nickname == "updated" && request.BirthDate == new DateOnly(1990, 5, 20)
            && request.Role == "Organizer")), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnUnauthorizedWithoutCallingService_When_UpdatingUserWithoutToken()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = client.PutAsJsonAsync($"/api/users/{Guid.NewGuid()}", new { name = "Ana" }).Result;

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _userService.Verify(service => service.UpdateUser(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<UpdateUserRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbiddenWithoutCallingService_When_NonAdministratorUpdatesUser(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var result = client.PutAsJsonAsync($"/api/users/{Guid.NewGuid()}", new { name = "Ana" }).Result;

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _userService.Verify(service => service.UpdateUser(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<UpdateUserRequest>()), Times.Never);
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Validation, HttpStatusCode.BadRequest)]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedError_When_UserServiceRejectsUpdate(NotificationErrorKind kind,
        HttpStatusCode status)
    {
        var notification = new Notification();
        notification.AddError("User update was rejected.", kind);
        _userService.Setup(service => service.UpdateUser(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<UpdateUserRequest>())).Returns(((User?)null, notification));
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = client.PutAsJsonAsync($"/api/users/{Guid.NewGuid()}", new
        {
            name = "Ana",
            lastName = "Gomez",
            email = "updated@mail.com",
            nickname = "updated",
            birthDate = "1990-05-20",
            role = "Player",
        }).Result;

        Assert.AreEqual(status, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "User update was rejected." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnOkWithNewRoleKeepingElo_When_UpdateUserDependenciesAreComposed()
    {
        var user = CreateUserWithElo("player", Role.Player, 1450);
        _userRepository.Setup(repository => repository.GetById(user.Id)).Returns(user);
        _enrollmentRepository.Setup(repository => repository.GetByPlayerId(user.Id)).Returns([]);
        _tournamentRepository.Setup(repository => repository.GetByOrganizerId(user.Id)).Returns([]);
        using var app = CreateApplication(true);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = PutUser(client, user.Id, "organizer", "Organizer");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = JsonSerializer.Deserialize<UserResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        Assert.AreEqual("Organizer", response.Role);
        Assert.AreEqual("organizer", response.Nickname);
        Assert.AreEqual(1450, response.Elo);
        _userRepository.Verify(repository => repository.Update(user), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnForbiddenWithoutSaving_When_AdministratorUpdatesOwnUserThroughComposedServices()
    {
        var administrator = CreateUser("admin", Role.Administrator);
        _userRepository.Setup(repository => repository.GetById(administrator.Id)).Returns(administrator);
        using var app = CreateApplication(true);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(administrator.Id, Role.Administrator));

        using var result = PutUser(client, administrator.Id, "admin", "Administrator");

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _userRepository.Verify(repository => repository.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictWithoutSaving_When_ComposedRoleChangeHasActiveEnrollment()
    {
        var player = CreateUser("player", Role.Player);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, CreateUser("organizer", Role.Organizer), Guid.NewGuid());
        var (enrollment, _) = Enrollment.Create(player, tournament!, DateTime.UtcNow, false, 0, []);
        _userRepository.Setup(repository => repository.GetById(player.Id)).Returns(player);
        _enrollmentRepository.Setup(repository => repository.GetByPlayerId(player.Id)).Returns([enrollment!]);
        _tournamentRepository.Setup(repository => repository.GetByOrganizerId(player.Id)).Returns([]);
        using var app = CreateApplication(true);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var result = PutUser(client, player.Id, "player", "Organizer");

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        _userRepository.Verify(repository => repository.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNoContent_When_AdministratorDeletesUser()
    {
        var administratorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _userService.Setup(service => service.DeleteUser(administratorId, userId)).Returns(new Notification());
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(administratorId, Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{userId}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
        Assert.AreEqual(0, result.Content.ReadAsStream().Length);
        _userService.Verify(service => service.DeleteUser(administratorId, userId), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnUnauthorizedWithoutCallingService_When_DeletingUserWithoutToken()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{Guid.NewGuid()}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        _userService.Verify(service => service.DeleteUser(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    public void Should_ReturnForbiddenWithoutCallingService_When_NonAdministratorDeletesUser(Role role)
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{Guid.NewGuid()}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        _userService.Verify(service => service.DeleteUser(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    [DataRow(NotificationErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow(NotificationErrorKind.NotFound, HttpStatusCode.NotFound)]
    [DataRow(NotificationErrorKind.Conflict, HttpStatusCode.Conflict)]
    public void Should_ReturnExpectedError_When_UserServiceRejectsDeletion(NotificationErrorKind kind,
        HttpStatusCode status)
    {
        var notification = new Notification();
        notification.AddError("User deletion was rejected.", kind);
        _userService.Setup(service => service.DeleteUser(It.IsAny<Guid>(), It.IsAny<Guid>())).Returns(notification);
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{Guid.NewGuid()}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(status, result.StatusCode);
        var response = JsonSerializer.Deserialize<ErrorResponse>(result.Content.ReadAsStream(),
            JsonSerializerOptions.Web);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "User deletion was rejected." }, response.Errors.ToArray());
    }

    [TestMethod]
    public void Should_ReturnNoContentAndDeactivateUser_When_DeleteUserDependenciesAreComposed()
    {
        var user = CreateUser("player", Role.Player);
        _userRepository.Setup(repository => repository.GetById(user.Id)).Returns(user);
        _enrollmentRepository.Setup(repository => repository.GetByPlayerId(user.Id)).Returns([]);
        _tournamentRepository.Setup(repository => repository.GetByOrganizerId(user.Id)).Returns([]);
        _battleRepository.Setup(repository => repository.GetUnresolvedByPlayerId(user.Id)).Returns([]);
        using var app = CreateApplication(true);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{user.Id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
        Assert.IsFalse(user.IsActive);
        _userRepository.Verify(repository => repository.Update(user), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnConflictAndKeepUserActive_When_ComposedDeletionHasUnresolvedBattle()
    {
        var player = CreateUser("player", Role.Player);
        var battle = CreateBattleOf(player);
        _userRepository.Setup(repository => repository.GetById(player.Id)).Returns(player);
        _enrollmentRepository.Setup(repository => repository.GetByPlayerId(player.Id)).Returns([]);
        _tournamentRepository.Setup(repository => repository.GetByOrganizerId(player.Id)).Returns([]);
        _battleRepository.Setup(repository => repository.GetUnresolvedByPlayerId(player.Id)).Returns([battle]);
        using var app = CreateApplication(true);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(Role.Administrator));

        using var httpMessage = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{player.Id}");
        using var result = client.Send(httpMessage);

        Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        Assert.IsTrue(player.IsActive);
        _userRepository.Verify(repository => repository.Update(It.IsAny<User>()), Times.Never);
    }

    private static Battle CreateBattleOf(User player)
    {
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, CreateUser("organizer", Role.Organizer), Guid.NewGuid());
        var players = new List<User> { player };
        players.AddRange(new[] { "second", "third", "fourth" }.Select(nickname => CreateUser(nickname, Role.Player)));
        var random = new Mock<IRandomPlayerSelector>();
        random.Setup(selector => selector.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User first, User _) => first);
        var round = tournament!.GenerateRound(players, new EloDescendingPairing(), random.Object).Round!;
        return round.Battles.Single(battle => battle.PlayerA.Id == player.Id || battle.PlayerB.Id == player.Id);
    }
}
