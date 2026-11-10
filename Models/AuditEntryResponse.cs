namespace Models;

public class AuditEntryResponse(Guid id, DateTime occurredAt, string entity, Guid entityId, string description,
    Guid userId, string userNickname)
{
    public Guid Id { get; } = id;

    public DateTime OccurredAt { get; } = occurredAt;

    public string Entity { get; } = entity;

    public Guid EntityId { get; } = entityId;

    public string Description { get; } = description;

    public Guid UserId { get; } = userId;

    public string UserNickname { get; } = userNickname;
}
