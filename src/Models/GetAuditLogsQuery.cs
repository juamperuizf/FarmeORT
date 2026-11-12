namespace Models;

public class GetAuditLogsQuery(string? entity, Guid? entityId, DateTime? from, DateTime? to)
{
    public string? Entity { get; } = entity;

    public Guid? EntityId { get; } = entityId;

    public DateTime? From { get; } = from;

    public DateTime? To { get; } = to;
}
