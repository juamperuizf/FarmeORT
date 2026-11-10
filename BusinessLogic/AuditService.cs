using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class AuditService(IAuditRepository auditRepository) : IAuditService
{
    public (IReadOnlyList<AuditEntryResponse>? Entries, Notification Notification) GetEntries(GetAuditLogsQuery query)
    {
        _ = auditRepository;
        return (null, new Notification());
    }
}
