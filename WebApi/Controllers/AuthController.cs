using Domain.Entities;
using IBusinessLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IUserService userService, IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterUserRequest request)
    {
        var (user, notification) = await userService.RegisterUser(request);

        if(notification.HasErrors)
        {
            return BadRequest(new ErrorResponse(notification.Errors));
        }

        return StatusCode(StatusCodes.Status201Created, ToResponse(user!));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var (response, notification) = await authService.Login(request);

        if(notification.HasErrors)
        {
            return BadRequest(new ErrorResponse(notification.Errors));
        }

        if(response is null)
        {
            return Unauthorized();
        }

        return Ok(response);
    }

    private static PlayerResponse ToResponse(User user)
    {
        return new PlayerResponse(user.Id, user.Name, user.Surname, user.Email, user.Nickname, user.Elo);
    }
}
