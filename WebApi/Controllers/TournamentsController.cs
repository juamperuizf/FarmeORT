using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Authorization;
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
            return NotificationHttpResult.From(notification);
        }

        return StatusCode(StatusCodes.Status201Created, ToResponse(tournament!));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(TournamentStatus? status, DateTime? dateFrom, DateTime? dateTo,
        string? name, Guid? requiredSkillId)
    {
        var query = new GetTournamentsQuery(status?.ToString(), dateFrom, dateTo, name, requiredSkillId);
        var isAuthenticated = User.Identity!.IsAuthenticated;
        var tournaments = await tournamentService.GetTournaments(query, isAuthenticated);

        return Ok(tournaments.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id)
    {
        var isAuthenticated = User.Identity!.IsAuthenticated;
        var (tournament, notification) = await tournamentService.GetTournament(id, isAuthenticated);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToDetailResponse(tournament!));
    }

    [HttpPut("{id:guid}")]
    [TypeFilter(typeof(AuthorizeFilter), Arguments = new object[] { AuthorizationConfiguration.AdministratorOnly })]
    public async Task<IActionResult> Update(Guid id, UpdateTournamentRequest request)
    {
        var (tournament, notification) = await tournamentService.UpdateTournament(id, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(tournament!));
    }

    private static TournamentDetailResponse ToDetailResponse(Tournament tournament)
    {
        return new TournamentDetailResponse(tournament.Id, tournament.Code, tournament.Name, tournament.Description,
            tournament.StartDate, tournament.EndDate, tournament.Capacity, tournament.Organizer.Id,
            tournament.Status.ToString(), tournament.RequiredSkills.Select(ToSkillResponse).ToList());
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
