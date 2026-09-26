using Domain.Entities;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/skills")]
public class SkillsController(ISkillService skillService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateSkillRequest request)
    {
        var (skill, notification) = await skillService.CreateSkill(request);

        if(notification.HasErrors)
        {
            return BadRequest(new ErrorResponse(notification.Errors));
        }

        return Created($"/api/skills/{skill!.Id}", ToResponse(skill));
    }

    private static SkillResponse ToResponse(Skill skill)
    {
        return new SkillResponse(skill.Id, skill.Code, skill.Name, skill.Description, skill.Category,
            skill.Difficulty, skill.IsActive);
    }
}
