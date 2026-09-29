using System.Security.Claims;
using Domain.Entities;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/me/skills")]
public class PlayerSkillsController(IPlayerSkillService playerSkillService) : ControllerBase
{
    [HttpGet]
    [TypeFilter(typeof(AuthorizeFilter), Arguments = new object[] { AuthorizationConfiguration.PlayerOnly })]
    public async Task<IActionResult> GetAll()
    {
        var playerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var declarations = await playerSkillService.GetSkills(playerId);
        return Ok(declarations.Select(ToResponse));
    }

    [HttpPost]
    [TypeFilter(typeof(AuthorizeFilter), Arguments = new object[] { AuthorizationConfiguration.PlayerOnly })]
    public async Task<IActionResult> Declare(PlayerSkillRequest request)
    {
        var playerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (playerSkill, notification) = await playerSkillService.DeclareSkill(playerId, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Created($"/api/me/skills/{playerSkill!.Skill.Id}", ToResponse(playerSkill));
    }

    private static PlayerSkillResponse ToResponse(PlayerSkill playerSkill)
    {
        return new PlayerSkillResponse(playerSkill.Skill.Id, playerSkill.Skill.Code, playerSkill.Skill.Name,
            playerSkill.MasteryLevel, playerSkill.DeclaredAt);
    }
}
