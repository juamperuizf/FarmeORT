using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Models;
using Moq;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class PlayersControllerTests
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

    private PlayersController CreateController()
    {
        return new PlayersController(_userService.Object);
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
