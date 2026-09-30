using Domain.Entities;
using Domain.Shared.Validation;

namespace IBusinessLogic;

public interface IEnrollmentService
{
    Task<(Enrollment? Enrollment, Notification Notification)> Enroll(Guid playerId, Guid tournamentId);

    Task<(Enrollment? Enrollment, Notification Notification)> Cancel(Guid playerId, Guid enrollmentId);
}
