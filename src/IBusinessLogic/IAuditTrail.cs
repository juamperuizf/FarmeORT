using Domain.Enums;

namespace IBusinessLogic;

public interface IAuditTrail
{
    void Record(AuditedEntity entity, Guid entityId, string description, Guid actorId);
}
