using System.Security.Claims;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/skill-importers")]
public class SkillImportersController(ISkillImportService skillImportService) : ControllerBase
{
    [HttpGet]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult GetAll()
    {
        return Ok(skillImportService.GetImporters());
    }

    [HttpPost("{name}/imports")]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Import(string name, ImportSkillsRequest request)
    {
        var (response, notification) = skillImportService.Import(
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), name, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(response);
    }
}
