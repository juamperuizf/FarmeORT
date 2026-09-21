using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("players")]
public class PlayersController(IUserService userService) : ControllerBase
{
    public IUserService UserService { get; } = userService;

    [HttpPost]
    public Task<IActionResult> Register(RegisterUserRequest request)
    {
        throw new NotImplementedException();
    }
}
