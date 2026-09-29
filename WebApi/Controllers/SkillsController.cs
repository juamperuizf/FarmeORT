using Domain.Entities;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/skills")]
public class SkillsController(ISkillService skillService) : ControllerBase
{
    [HttpPost]
    [TypeFilter(typeof(AuthorizeFilter), Arguments = new object[] { AuthorizationConfiguration.AdministratorOnly })]
    public async Task<IActionResult> Create(CreateSkillRequest request)
    {
        var (skill, notification) = await skillService.CreateSkill(request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Created($"/api/skills/{skill!.Id}", ToResponse(skill));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(string? name, string? category, int? difficulty, bool? isActive)
    {
        var skills = await skillService.GetSkills(new GetSkillsQuery(name, category, difficulty, isActive));

        return Ok(skills.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (skill, notification) = await skillService.GetSkill(id);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(skill!));
    }

    [HttpPut("{id:guid}")]
    [TypeFilter(typeof(AuthorizeFilter), Arguments = new object[] { AuthorizationConfiguration.AdministratorOnly })]
    public async Task<IActionResult> Update(Guid id, UpdateSkillRequest request)
    {
        var (skill, notification) = await skillService.UpdateSkill(id, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        if(skill is null)
        {
            return NotFound();
        }

        return Ok(ToResponse(skill));
    }

    private static SkillResponse ToResponse(Skill skill)
    {
        return new SkillResponse(skill.Id, skill.Code, skill.Name, skill.Description, skill.Category,
            skill.Difficulty, skill.IsActive);
    }
}
