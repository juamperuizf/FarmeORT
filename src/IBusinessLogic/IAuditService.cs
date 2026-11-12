using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IAuditService
{
    (IReadOnlyList<AuditEntryResponse>? Entries, Notification Notification) GetEntries(GetAuditLogsQuery query);
}
