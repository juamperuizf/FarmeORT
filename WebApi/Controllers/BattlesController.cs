using Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/battles")]
public class BattlesController : ControllerBase
{
    [HttpPost("{id:guid}/skills")]
    [AuthorizationFilter(Role.Player)]
    public IActionResult LaunchSkill(Guid id)
    {
        return Ok(id);
    }
}
