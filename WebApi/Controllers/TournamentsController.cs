using Domain.Entities;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/tournaments")]
public class TournamentsController(ITournamentService tournamentService) : ControllerBase
{
    [HttpPost]
    [TypeFilter(typeof(AuthorizeFilter), Arguments = new object[] { AuthorizationConfiguration.AdministratorOnly })]
    public async Task<IActionResult> Create(CreateTournamentRequest request)
    {
        var (tournament, notification) = await tournamentService.CreateTournament(request);

        if(notification.HasErrors)
        {
            return BadRequest(new ErrorResponse(notification.Errors));
        }

        return StatusCode(StatusCodes.Status201Created, ToResponse(tournament!));
    }

    private static TournamentResponse ToResponse(Tournament tournament)
    {
        return new TournamentResponse(tournament.Id, tournament.Code, tournament.Name, tournament.Description,
            tournament.StartDate, tournament.EndDate, tournament.Capacity, tournament.Organizer.Id,
            tournament.Status.ToString());
    }
}
