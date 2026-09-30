using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class EnrollmentService(IUserRepository userRepository, ITournamentRepository tournamentRepository,
    IPlayerSkillRepository playerSkillRepository, IEnrollmentRepository enrollmentRepository,
    ITransactionRunner transactionRunner) : IEnrollmentService
{
    public Task<(Enrollment? Enrollment, Notification Notification)> Enroll(Guid playerId, Guid tournamentId)
    {
        return transactionRunner.ExecuteAsync<(Enrollment?, Notification)>(async () =>
        {
            var tournament = await tournamentRepository.GetByIdAsync(tournamentId);
            if(tournament is null)
            {
                return (null, NotFound("Tournament was not found."));
            }

            var player = await userRepository.GetByIdAsync(playerId);
            if(player is null)
            {
                return (null, NotFound("Player was not found."));
            }

            var hasAcceptedEnrollment = await enrollmentRepository.ExistsAcceptedAsync(playerId, tournamentId);
            var acceptedCount = await enrollmentRepository.CountAcceptedAsync(tournamentId);
            var declarations = await playerSkillRepository.GetByPlayerIdAsync(playerId);
            var (enrollment, notification) = Enrollment.Create(player, tournament, DateTime.UtcNow,
                hasAcceptedEnrollment, acceptedCount, declarations.Select(declaration => declaration.Skill).ToList());
            if(notification.HasErrors)
            {
                return (null, notification);
            }

            await enrollmentRepository.AddAsync(enrollment!);
            return (enrollment, notification);
        });
    }

    public Task<(Enrollment? Enrollment, Notification Notification)> Cancel(Guid playerId, Guid enrollmentId)
    {
        return transactionRunner.ExecuteAsync<(Enrollment?, Notification)>(async () =>
        {
            var enrollment = await enrollmentRepository.GetByIdAsync(enrollmentId);
            if(enrollment is null)
            {
                return (null, NotFound("Enrollment was not found."));
            }

            if(enrollment.Player.Id != playerId)
            {
                var forbidden = new Notification();
                forbidden.AddError("Only the player who owns the enrollment can cancel it.",
                    NotificationErrorKind.Forbidden);
                return (null, forbidden);
            }

            var notification = enrollment.Cancel();
            if(notification.HasErrors)
            {
                return (null, notification);
            }

            await enrollmentRepository.UpdateAsync(enrollment);
            return (enrollment, notification);
        });
    }

    public async Task<(IReadOnlyList<Enrollment>? Enrollments, Notification Notification)> GetEnrollments(Guid actorId,
        Role actorRole, GetEnrollmentsQuery query)
    {
        if(actorRole != Role.Player && actorRole != Role.Organizer && actorRole != Role.Administrator)
        {
            var forbidden = new Notification();
            forbidden.AddError("Role cannot consult enrollments.", NotificationErrorKind.Forbidden);
            return (null, forbidden);
        }

        var (status, notification) = ValidateQuery(query);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var filter = new EnrollmentFilter(actorRole == Role.Player ? actorId : null,
            actorRole == Role.Organizer ? actorId : null, query.TournamentId, status, query.DateFrom, query.DateTo);
        return (await enrollmentRepository.GetAllAsync(filter), notification);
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
                notification.AddError("Enrollment status is invalid.");
            }
        }

        if(query.DateFrom > query.DateTo)
        {
            notification.AddError("Date from must not be after date to.");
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
