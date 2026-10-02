using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult GetAll(string? name, string? lastName, string? nickname)
    {
        var users = userService.GetUsers(new GetUsersQuery(name, lastName, nickname));

        return Ok(users.Select(ToResponse));
    }

    private static UserResponse ToResponse(User user)
    {
        return new UserResponse(user.Id, user.Name, user.Surname, user.Email, user.Nickname, user.Birthday,
            user.Role.ToString(), user.Elo);
    }
}
