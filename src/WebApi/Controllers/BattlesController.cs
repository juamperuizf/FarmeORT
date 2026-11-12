using System.Security.Claims;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/battles")]
public class BattlesController(IBattleService battleService) : ControllerBase
{
    [HttpPost("{id:guid}/launches")]
    [AuthorizationFilter(Role.Player)]
    public IActionResult LaunchSkill(Guid id, LaunchSkillRequest request)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (response, notification) = battleService.LaunchSkill(actorId, id, request);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Created($"/api/battles/{id}/launches/{response!.Id}", response);
    }

    [HttpGet]
    [AuthorizationFilter(Role.Player, Role.Organizer, Role.Administrator)]
    public IActionResult GetAll(Guid? tournamentId, BattleStatus? status, int? round, Guid? playerId)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = Enum.Parse<Role>(User.FindFirstValue(ClaimTypes.Role)!);
        var query = new GetBattlesQuery(tournamentId, status?.ToString(), round, playerId);
        var (battles, notification) = battleService.GetBattles(actorId, role, query);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(battles);
    }

    [HttpGet("/api/me/battles")]
    [AuthorizationFilter(Role.Player)]
    public IActionResult GetMyBattles(bool myTurn = false)
    {
        var playerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(battleService.GetMyBattles(playerId, myTurn));
    }

    [HttpGet("{id:guid}")]
    [AuthorizationFilter(Role.Player, Role.Organizer, Role.Administrator)]
    public IActionResult GetById(Guid id)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = Enum.Parse<Role>(User.FindFirstValue(ClaimTypes.Role)!);
        var (battle, notification) = battleService.GetBattle(actorId, role, id);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(battle);
    }

    [HttpPatch("{id:guid}")]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult ResolveBattle(Guid id, ResolveBattleRequest request)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (response, notification) = battleService.ResolveBattle(actorId, id, request);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(response);
    }
}
