using System.Security.Claims;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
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
        var (tournament, notification) = tournamentService.CreateTournament(ActorId(), request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Created($"/api/tournaments/{tournament!.Id}", ToResponse(tournament));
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
        var (tournament, notification) = tournamentService.UpdateTournament(ActorId(), id, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(tournament!));
    }

    [HttpPatch("{id:guid}")]
    [AuthorizationFilter(Role.Administrator, Role.Organizer)]
    public IActionResult ChangeStatus(Guid id, ChangeTournamentStatusRequest request)
    {
        var role = Enum.Parse<Role>(User.FindFirstValue(ClaimTypes.Role)!);
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        return request.Status switch
        {
            nameof(TournamentStatus.Finished) => Finish(id, role, actorId),
            nameof(TournamentStatus.Cancelled) => Cancel(id, role, actorId),
            nameof(TournamentStatus.Suspended) => Suspend(id, role, actorId, request.Reason),
            nameof(TournamentStatus.InProgress) => Resume(id, role, actorId),
            _ => BadRequest(new ErrorResponse(["El estado debe ser Cancelled, Finished, Suspended o InProgress."]))
        };
    }

    private IActionResult Finish(Guid id, Role role, Guid actorId)
    {
        if(role != Role.Organizer)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var (response, notification) = tournamentService.FinishTournament(actorId, id);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(response);
    }

    private IActionResult Cancel(Guid id, Role role, Guid actorId)
    {
        if(role != Role.Administrator)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var (tournament, notification) = tournamentService.CancelTournament(actorId, id);
        return ToStatusChangeResult(tournament, notification);
    }

    private IActionResult Suspend(Guid id, Role role, Guid actorId, string? reason)
    {
        if(role != Role.Organizer)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var (tournament, notification) = tournamentService.SuspendTournament(actorId, id, reason);
        return ToStatusChangeResult(tournament, notification);
    }

    private IActionResult Resume(Guid id, Role role, Guid actorId)
    {
        if(role != Role.Organizer)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var (tournament, notification) = tournamentService.ResumeTournament(actorId, id);
        return ToStatusChangeResult(tournament, notification);
    }

    private IActionResult ToStatusChangeResult(Tournament? tournament, Notification notification)
    {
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
            tournament.Status.ToString(), tournament.AcceptedEnrollmentsCount, GetOrganizerName(tournament),
            tournament.RequiredSkills.Select(ToSkillResponse).ToList(),
            tournament.Enrollments.Where(enrollment => enrollment.Status == EnrollmentStatus.Accepted)
                .Select(enrollment => new PlayerSummaryResponse(enrollment.Player.Nickname, enrollment.Player.Elo)).ToList(),
            tournament.Rounds.OrderBy(round => round.Number).Select(ToRoundResponse).ToList(),
            tournament.Champion?.Nickname, tournament.EloRuleId, tournament.SuspensionReason);
    }

    private static RoundResponse ToRoundResponse(Round round)
    {
        return new RoundResponse(round.Number, round.Battles.Select(battle => new BattleSummaryResponse(battle.Id,
            battle.PlayerA.Nickname, battle.PlayerB.Nickname, battle.Winner?.Nickname, battle.Status.ToString()))
            .ToList());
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
            tournament.Status.ToString(), tournament.AcceptedEnrollmentsCount, GetOrganizerName(tournament), tournament.EloRuleId);
    }

    private static string GetOrganizerName(Tournament tournament)
    {
        return $"{tournament.Organizer.Name} {tournament.Organizer.Surname}";
    }

    private Guid ActorId()
    {
        return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
