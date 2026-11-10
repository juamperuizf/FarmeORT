using Domain.Enums;

namespace IDataAccess;

public class AuditFilter(AuditedEntity entity, Guid entityId, DateTime from, DateTime to)
{
    public AuditedEntity Entity { get; } = entity;

    public Guid EntityId { get; } = entityId;

    public DateTime From { get; } = from;

    public DateTime To { get; } = to;
}
