using System.Security.Claims;
using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/tournaments")]
public class TournamentsController(ITournamentService tournamentService) : ControllerBase
{
    [HttpPost]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Create(CreateTournamentRequest request)
    {
        var (tournament, notification) = tournamentService.CreateTournament(request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return StatusCode(StatusCodes.Status201Created, ToResponse(tournament!));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult GetAll(TournamentStatus? status, DateTime? dateFrom, DateTime? dateTo,
        string? name, Guid? requiredSkillId)
    {
        var query = new GetTournamentsQuery(status?.ToString(), dateFrom, dateTo, name, requiredSkillId);
        var isAuthenticated = User.Identity!.IsAuthenticated;
        var tournaments = tournamentService.GetTournaments(query, isAuthenticated);

        return Ok(tournaments.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public IActionResult GetById(Guid id)
    {
        var isAuthenticated = User.Identity!.IsAuthenticated;
        var (tournament, notification) = tournamentService.GetTournament(id, isAuthenticated);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToDetailResponse(tournament!));
    }

    [HttpPut("{id:guid}")]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Update(Guid id, UpdateTournamentRequest request)
    {
        var (tournament, notification) = tournamentService.UpdateTournament(id, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(tournament!));
    }

    [HttpPost("{id:guid}/cancel")]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Cancel(Guid id)
    {
        var (tournament, notification) = tournamentService.CancelTournament(id);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(tournament!));
    }

    [HttpPost("{id:guid}/finish")]
    [AuthorizationFilter(Role.Organizer)]
    public IActionResult Finish(Guid id)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (response, notification) = tournamentService.FinishTournament(actorId, id);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(response);
    }

    private static TournamentDetailResponse ToDetailResponse(Tournament tournament)
    {
        return new TournamentDetailResponse(tournament.Id, tournament.Code, tournament.Name, tournament.Description,
            tournament.StartDate, tournament.EndDate, tournament.Capacity, tournament.Organizer.Id,
            tournament.Status.ToString(), tournament.RequiredSkills.Select(ToSkillResponse).ToList(),
            tournament.Enrollments.Where(enrollment => enrollment.Status == EnrollmentStatus.Accepted)
                .Select(enrollment => new PlayerSummaryResponse(enrollment.Player.Nickname, enrollment.Player.Elo)).ToList(),
            tournament.Rounds.OrderBy(round => round.Number).Select(ToRoundResponse).ToList(),
            tournament.Champion?.Nickname);
    }

    private static RoundResponse ToRoundResponse(Round round)
    {
        return new RoundResponse(round.Number, round.Battles.Select(battle => new BattleSummaryResponse(battle.Id,
            battle.PlayerA.Nickname, battle.PlayerB.Nickname, battle.Winner?.Nickname)).ToList());
    }

    private static SkillResponse ToSkillResponse(Skill skill)
    {
        return new SkillResponse(skill.Id, skill.Code, skill.Name, skill.Description, skill.Category,
            skill.Difficulty, skill.IsActive);
    }

    private static TournamentResponse ToResponse(Tournament tournament)
    {
        return new TournamentResponse(tournament.Id, tournament.Code, tournament.Name, tournament.Description,
            tournament.StartDate, tournament.EndDate, tournament.Capacity, tournament.Organizer.Id,
            tournament.Status.ToString());
    }
}
