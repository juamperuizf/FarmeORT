using Domain.Enums;

namespace Domain.Entities;

public class AuditEntry
{
    private AuditEntry()
    {
    }

    public Guid Id { get; private set; }

    public DateTime OccurredAt { get; private set; }

    public AuditedEntity Entity { get; private set; }

    public Guid EntityId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public Guid UserId { get; private set; }

    public string UserNickname { get; private set; } = string.Empty;

    public static AuditEntry Create(AuditedEntity entity, Guid entityId, string description, User actor,
        DateTime occurredAt)
    {
        return new AuditEntry
        {
            Id = Guid.NewGuid(),
            OccurredAt = occurredAt,
            Entity = entity,
            EntityId = entityId,
            Description = description,
            UserId = actor.Id,
            UserNickname = actor.Nickname
        };
    }
}
