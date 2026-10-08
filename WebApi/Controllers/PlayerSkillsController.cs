using System.Security.Claims;
using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/me/skills")]
public class PlayerSkillsController(IPlayerSkillService playerSkillService) : ControllerBase
{
    [HttpGet]
    [AuthorizationFilter(Role.Player)]
    public IActionResult GetAll()
    {
        var playerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var declarations = playerSkillService.GetSkills(playerId);
        return Ok(declarations.Select(ToResponse));
    }

    [HttpPost]
    [AuthorizationFilter(Role.Player)]
    public IActionResult Declare(PlayerSkillRequest request)
    {
        var playerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (playerSkill, notification) = playerSkillService.DeclareSkill(playerId, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Created($"/api/me/skills/{playerSkill!.Skill.Id}", ToResponse(playerSkill));
    }

    [HttpDelete("{skillId:guid}")]
    [AuthorizationFilter(Role.Player)]
    public IActionResult Remove(Guid skillId)
    {
        var playerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var notification = playerSkillService.RemoveSkill(playerId, skillId);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return NoContent();
    }

    private static PlayerSkillResponse ToResponse(PlayerSkill playerSkill)
    {
        return new PlayerSkillResponse(playerSkill.Skill.Id, playerSkill.Skill.Code, playerSkill.Skill.Name,
            playerSkill.MasteryLevel, playerSkill.DeclaredAt);
    }
}
