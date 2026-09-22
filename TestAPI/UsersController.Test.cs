using System.Net;
using System.Net.Http.Json;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Models;
using Moq;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class UsersControllerTests
{
    private readonly Mock<IUserService> _userService = new();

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

    private UsersController CreateController()
    {
        return new UsersController(_userService.Object);
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddControllers().AddApplicationPart(typeof(UsersController).Assembly);
        builder.Services.AddSingleton(_userService.Object);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public async Task Should_ReturnCreated_When_PostingToAuthRegister()
    {
        var player = CreatePlayer();
        _userService.Setup(s => s.RegisterUser(It.IsAny<RegisterUserRequest>()))
            .ReturnsAsync((player, new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var result = await client.PostAsJsonAsync("/api/auth/register", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<PlayerResponse>();
        Assert.IsNotNull(response);
        Assert.AreEqual(player.Id, response.Id);
    }

    [TestMethod]
    public async Task Should_ReturnCreatedWithPlayerData_When_RegistrationSucceeds()
    {
        var request = ValidRequest();
        var player = CreatePlayer();
        _userService.Setup(s => s.RegisterUser(request)).ReturnsAsync((player, new Notification()));
        var controller = CreateController();

        var result = await controller.Register(request) as ObjectResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(StatusCodes.Status201Created, result.StatusCode);
        var response = result.Value as PlayerResponse;
        Assert.IsNotNull(response);
        Assert.AreEqual(player.Id, response.Id);
        Assert.AreEqual("brunop", response.Nickname);
        Assert.AreEqual(1200, response.Elo);
    }

    [TestMethod]
    public async Task Should_ReturnBadRequestWithErrors_When_RegistrationHasErrors()
    {
        var request = ValidRequest();
        var notification = new Notification();
        notification.AddError("Email is already registered.");
        _userService.Setup(s => s.RegisterUser(request)).ReturnsAsync(((User?)null, notification));
        var controller = CreateController();

        var result = await controller.Register(request) as BadRequestObjectResult;

        Assert.IsNotNull(result);
        var response = result.Value as ErrorResponse;
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "Email is already registered." }, response.Errors.ToArray());
    }
}
