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
        var (user, _) = await UserService.RegisterUser(request);
        var response = new PlayerResponse(user!.Id, user.Name, user.Surname, user.Email, user.Nickname, user.Elo);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
