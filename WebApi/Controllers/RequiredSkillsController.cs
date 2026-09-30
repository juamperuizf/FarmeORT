using System.Security.Claims;
using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/tournaments/{tournamentId:guid}/required-skills")]
public class RequiredSkillsController(IRequiredSkillService requiredSkillService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(Guid tournamentId)
    {
        var (skills, notification) = await requiredSkillService.GetRequiredSkills(tournamentId,
            User.Identity!.IsAuthenticated);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(skills!.Select(ToResponse));
    }

    [HttpPost]
    [AuthorizationFilter(Role.Organizer)]
    public async Task<IActionResult> Add(Guid tournamentId, RequiredSkillRequest request)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (skills, notification) = await requiredSkillService.AddRequiredSkill(actorId, tournamentId, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(skills!.Select(ToResponse));
    }

    [HttpDelete("{skillId:guid}")]
    [AuthorizationFilter(Role.Organizer)]
    public async Task<IActionResult> Remove(Guid tournamentId, Guid skillId)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var notification = await requiredSkillService.RemoveRequiredSkill(actorId, tournamentId, skillId);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return NoContent();
    }

    private static SkillResponse ToResponse(Skill skill)
    {
        return new SkillResponse(skill.Id, skill.Code, skill.Name, skill.Description, skill.Category,
            skill.Difficulty, skill.IsActive);
    }
}
