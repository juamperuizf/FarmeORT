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
        var (skill, _) = await skillService.CreateSkill(request);

        return Created($"/api/skills/{skill!.Id}", ToResponse(skill));
    }

    private static SkillResponse ToResponse(Skill skill)
    {
        return new SkillResponse(skill.Id, skill.Code, skill.Name, skill.Description, skill.Category,
            skill.Difficulty, skill.IsActive);
    }
}
