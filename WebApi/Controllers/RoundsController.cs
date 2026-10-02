using System.Security.Claims;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/tournaments/{tournamentId:guid}/rounds")]
public class RoundsController(IRoundService roundService) : ControllerBase
{
    [HttpPost]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult Generate(Guid tournamentId)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (response, notification) = roundService.GenerateRound(actorId, tournamentId);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return StatusCode(StatusCodes.Status201Created, response);
    }
}
