using System.Security.Claims;
using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/skills")]
public class SkillsController(ISkillService skillService) : ControllerBase
{
    [HttpPost]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Create(CreateSkillRequest request)
    {
        var (skill, notification) = skillService.CreateSkill(ActorId(), request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Created($"/api/skills/{skill!.Id}", ToResponse(skill));
    }

    [HttpGet]
    public IActionResult GetAll(string? name, string? category, int? difficulty, bool? isActive)
    {
        var skills = skillService.GetSkills(new GetSkillsQuery(name, category, difficulty, isActive));

        return Ok(skills.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id)
    {
        var (skill, notification) = skillService.GetSkill(id);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(skill!));
    }

    [HttpPut("{id:guid}")]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Update(Guid id, UpdateSkillRequest request)
    {
        var (skill, notification) = skillService.UpdateSkill(Guid.Empty, id, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(skill!));
    }

    private static SkillResponse ToResponse(Skill skill)
    {
        return new SkillResponse(skill.Id, skill.Code, skill.Name, skill.Description, skill.Category,
            skill.Difficulty, skill.IsActive);
    }

    private Guid ActorId()
    {
        return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
