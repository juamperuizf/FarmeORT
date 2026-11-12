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
        var notification = new Notification();
        var entity = ParseEntity(query.Entity, notification);
        if(query.EntityId is null || query.EntityId == Guid.Empty)
        {
            notification.AddError("El id de la entidad es obligatorio.");
        }

        if(query.From is null)
        {
            notification.AddError("La fecha y hora desde es obligatoria.");
        }

        if(query.To is null)
        {
            notification.AddError("La fecha y hora hasta es obligatoria.");
        }

        if(query.From >= query.To)
        {
            notification.AddError("La fecha y hora desde debe ser anterior a la fecha y hora hasta.");
        }

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var filter = new AuditFilter(entity!.Value, query.EntityId!.Value, query.From!.Value, query.To!.Value);
        var entries = auditRepository.GetAll(filter).Select(ToResponse).ToList();
        return (entries, notification);
    }

    private static AuditedEntity? ParseEntity(string? value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("La entidad es obligatoria.");
            return null;
        }

        if(!Enum.TryParse<AuditedEntity>(value.Trim(), true, out var entity)
           || !Enum.IsDefined(entity))
        {
            notification.AddError("La entidad debe ser Skill o Tournament.");
            return null;
        }

        return entity;
    }

    private static AuditEntryResponse ToResponse(AuditEntry entry)
    {
        return new AuditEntryResponse(entry.Id, entry.OccurredAt, entry.Entity.ToString(), entry.EntityId,
            entry.Description, entry.UserId, entry.UserNickname);
    }
}
