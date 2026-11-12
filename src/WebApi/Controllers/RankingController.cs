using IBusinessLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/ranking")]
public class RankingController(IRankingService rankingService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult GetRanking(int? top, Guid? tournamentId)
    {
        var (ranking, notification) = rankingService.GetRanking(new GetRankingQuery(top, tournamentId));
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ranking);
    }
}
