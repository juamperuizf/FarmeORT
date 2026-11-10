using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using IDataAccess;

namespace BusinessLogic;

public class AuditTrail(IAuditRepository auditRepository, IUserRepository userRepository, TimeProvider clock)
    : IAuditTrail
{
    public void Record(AuditedEntity entity, Guid entityId, string description, Guid actorId)
    {
        var actor = userRepository.GetById(actorId)!;
        auditRepository.Stage(AuditEntry.Create(entity, entityId, description, actor, clock.GetUtcNow().UtcDateTime));
    }
}
