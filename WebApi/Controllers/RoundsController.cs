using Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/tournaments/{tournamentId:guid}/rounds")]
public class RoundsController : ControllerBase
{
    [HttpPost]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult Generate(Guid tournamentId)
    {
        return StatusCode(StatusCodes.Status501NotImplemented);
    }
}
