using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IEnrollmentService
{
    Task<(Enrollment? Enrollment, Notification Notification)> Enroll(Guid playerId, Guid tournamentId);

    (Enrollment? Enrollment, Notification Notification) Cancel(Guid playerId, Guid enrollmentId);

    (IReadOnlyList<Enrollment>? Enrollments, Notification Notification) GetEnrollments(Guid actorId,
        Role actorRole, GetEnrollmentsQuery query);
}
