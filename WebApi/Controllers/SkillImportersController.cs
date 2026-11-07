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
        skillImportService.GetImporters();
        return Ok(new List<ImporterResponse>());
    }
}
