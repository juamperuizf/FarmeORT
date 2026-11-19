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
    [HttpPost("/api/players")]
    [AllowAnonymous]
    public IActionResult Register(RegisterUserRequest request)
    {
        var (user, notification) = userService.RegisterUser(request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return StatusCode(StatusCodes.Status201Created, ToResponse(user!));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult Login(LoginRequest request)
    {
        var (response, notification) = authService.Login(request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(response!);
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        return NoContent();
    }

    private static PlayerResponse ToResponse(User user)
    {
        return new PlayerResponse(user.Id, user.Name, user.Surname, user.Email, user.Nickname, user.Elo);
    }
}
