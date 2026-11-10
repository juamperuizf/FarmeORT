using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class AuditService(IAuditRepository auditRepository) : IAuditService
{
    public (IReadOnlyList<AuditEntryResponse>? Entries, Notification Notification) GetEntries(GetAuditLogsQuery query)
    {
        var filter = new AuditFilter(Enum.Parse<AuditedEntity>(query.Entity!), query.EntityId!.Value,
            query.From!.Value, query.To!.Value);
        var entries = auditRepository.GetAll(filter).Select(ToResponse).ToList();
        return (entries, new Notification());
    }

    private static AuditEntryResponse ToResponse(AuditEntry entry)
    {
        return new AuditEntryResponse(entry.Id, entry.OccurredAt, entry.Entity.ToString(), entry.EntityId,
            entry.Description, entry.UserId, entry.UserNickname);
    }
}
