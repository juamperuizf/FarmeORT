using Domain.Entities;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;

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
        throw new NotImplementedException();
    }

    private static Notification NotFound(string message)
    {
        var notification = new Notification();
        notification.AddError(message, NotificationErrorKind.NotFound);
        return notification;
    }
}
