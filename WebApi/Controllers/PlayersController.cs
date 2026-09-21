using Domain.Entities;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("players")]
public class PlayersController(IUserService userService) : ControllerBase
{
    private IUserService UserService { get; } = userService;

    [HttpPost]
    public async Task<IActionResult> Register(RegisterUserRequest request)
    {
        var (user, notification) = await userService.RegisterUser(request);

        if(notification.HasErrors)
        {
            return BadRequest(new ErrorResponse(notification.Errors));
        }

        return StatusCode(StatusCodes.Status201Created, ToResponse(user!));
    }

    private static PlayerResponse ToResponse(User user)
    {
        return new PlayerResponse(user.Id, user.Name, user.Surname, user.Email, user.Nickname, user.Elo);
    }
}
