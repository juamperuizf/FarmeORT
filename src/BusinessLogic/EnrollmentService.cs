using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class EnrollmentService(IUserRepository userRepository, ITournamentRepository tournamentRepository,
    IPlayerSkillRepository playerSkillRepository, IEnrollmentRepository enrollmentRepository) : IEnrollmentService
{
    public (Enrollment? Enrollment, Notification Notification) Enroll(Guid playerId, Guid tournamentId)
    {
        var tournament = tournamentRepository.GetById(tournamentId);
        if(tournament is null)
        {
            return (null, NotFound("No se encontró el torneo."));
        }

        var player = userRepository.GetById(playerId);
        if(player is null)
        {
            return (null, NotFound("No se encontró el jugador."));
        }

        var hasAcceptedEnrollment = enrollmentRepository.ExistsAccepted(playerId, tournamentId);
        var acceptedCount = enrollmentRepository.CountAccepted(tournamentId);
        var declarations = playerSkillRepository.GetByPlayerId(playerId);
        var (enrollment, notification) = Enrollment.Create(player, tournament, DateTime.UtcNow,
            hasAcceptedEnrollment, acceptedCount, declarations.Select(declaration => declaration.Skill).ToList());
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        enrollmentRepository.Add(enrollment!);
        return (enrollment, notification);
    }

    public (Enrollment? Enrollment, Notification Notification) Cancel(Guid playerId, Guid enrollmentId)
    {
        var enrollment = enrollmentRepository.GetById(enrollmentId);
        if(enrollment is null)
        {
            return (null, NotFound("No se encontró la inscripción."));
        }

        if(enrollment.Player.Id != playerId)
        {
            var forbidden = new Notification();
            forbidden.AddError("Solo el jugador dueño de la inscripción puede cancelarla.",
                NotificationErrorKind.Forbidden);
            return (null, forbidden);
        }

        var notification = enrollment.Cancel();
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        enrollmentRepository.Update(enrollment);
        return (enrollment, notification);
    }

    public (IReadOnlyList<Enrollment>? Enrollments, Notification Notification) GetEnrollments(Guid actorId,
        Role actorRole, GetEnrollmentsQuery query)
    {
        if(actorRole != Role.Player && actorRole != Role.Organizer && actorRole != Role.Administrator)
        {
            var forbidden = new Notification();
            forbidden.AddError("El rol no puede consultar inscripciones.", NotificationErrorKind.Forbidden);
            return (null, forbidden);
        }

        var (status, notification) = ValidateQuery(query);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var filter = new EnrollmentFilter(actorRole == Role.Player ? actorId : null,
            actorRole == Role.Organizer ? actorId : null, query.TournamentId, status, query.DateFrom, query.DateTo);
        return (enrollmentRepository.GetAll(filter), notification);
    }

    private static (EnrollmentStatus? Status, Notification Notification) ValidateQuery(GetEnrollmentsQuery query)
    {
        var notification = new Notification();
        EnrollmentStatus? status = null;
        if(query.Status is not null)
        {
            if(Enum.TryParse<EnrollmentStatus>(query.Status, true, out var parsed) && Enum.IsDefined(parsed))
            {
                status = parsed;
            }
            else
            {
                notification.AddError("El estado de la inscripción no es válido.");
            }
        }

        if(query.DateFrom > query.DateTo)
        {
            notification.AddError("La fecha desde no puede ser posterior a la fecha hasta.");
        }

        return (status, notification);
    }

    private static Notification NotFound(string message)
    {
        var notification = new Notification();
        notification.AddError(message, NotificationErrorKind.NotFound);
        return notification;
    }
}
