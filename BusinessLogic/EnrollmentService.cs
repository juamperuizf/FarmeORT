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
        throw new NotImplementedException();
    }
}
