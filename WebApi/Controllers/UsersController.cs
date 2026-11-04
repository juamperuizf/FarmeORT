using System.Security.Claims;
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
    [HttpPost]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Create(CreateUserRequest request)
    {
        var (user, notification) = userService.CreateUser(request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Created($"/api/users/{user!.Id}", ToResponse(user));
    }

    [HttpGet]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult GetAll(string? name, string? lastName, string? nickname, Role? role)
    {
        var users = userService.GetUsers(new GetUsersQuery(name, lastName, nickname, role?.ToString()));

        return Ok(users.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult GetById(Guid id)
    {
        var (user, notification) = userService.GetUser(id);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(user!));
    }

    [HttpPut("{id:guid}")]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Update(Guid id, UpdateUserRequest request)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (user, notification) = userService.UpdateUser(actorId, id, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(user!));
    }

    [HttpDelete("{id:guid}")]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Delete(Guid id)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var notification = userService.DeleteUser(actorId, id);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return NoContent();
    }

    private static UserResponse ToResponse(User user)
    {
        return new UserResponse(user.Id, user.Name, user.Surname, user.Email, user.Nickname, user.Birthday,
            user.Role.ToString(), user.Elo);
    }
}
