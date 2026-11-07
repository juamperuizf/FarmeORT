using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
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
}
