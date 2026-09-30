using System.Security.Claims;
using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/enrollments")]
public class EnrollmentsController(IEnrollmentService enrollmentService) : ControllerBase
{
    [HttpPost("/api/tournaments/{tournamentId:guid}/enrollments")]
    [AuthorizationFilter(Role.Player)]
    public async Task<IActionResult> Enroll(Guid tournamentId)
    {
        var playerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (enrollment, notification) = await enrollmentService.Enroll(playerId, tournamentId);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return StatusCode(StatusCodes.Status201Created, ToResponse(enrollment!));
    }

    [HttpPost("{id:guid}/cancel")]
    [AuthorizationFilter(Role.Player)]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var playerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (enrollment, notification) = await enrollmentService.Cancel(playerId, id);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(enrollment!));
    }

    [HttpGet]
    [AuthorizationFilter(Role.Player, Role.Organizer, Role.Administrator)]
    public async Task<IActionResult> GetAll(Guid? tournamentId, EnrollmentStatus? status, DateTime? dateFrom,
        DateTime? dateTo)
    {
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = Enum.Parse<Role>(User.FindFirstValue(ClaimTypes.Role)!);
        var query = new GetEnrollmentsQuery(tournamentId, status?.ToString(), dateFrom, dateTo);
        var (enrollments, notification) = await enrollmentService.GetEnrollments(actorId, role, query);
        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(enrollments!.Select(ToResponse));
    }

    private static EnrollmentResponse ToResponse(Enrollment enrollment)
    {
        return new EnrollmentResponse(enrollment.Id, enrollment.Player.Nickname, enrollment.Player.Elo,
            enrollment.Tournament.Id, enrollment.Tournament.Name, enrollment.Status.ToString(), enrollment.RegisteredAt);
    }
}
