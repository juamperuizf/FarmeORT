using Domain.Enums;
using IBusinessLogic;
using IDataAccess;

namespace BusinessLogic;

public class AuditTrail(IAuditRepository auditRepository, IUserRepository userRepository, TimeProvider clock)
    : IAuditTrail
{
    public void Record(AuditedEntity entity, Guid entityId, string description, Guid actorId)
    {
        _ = auditRepository;
        _ = userRepository;
        _ = clock;
    }
}
