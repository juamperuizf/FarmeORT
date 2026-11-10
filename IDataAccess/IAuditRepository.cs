using Domain.Entities;

namespace IDataAccess;

public interface IAuditRepository
{
    IReadOnlyList<AuditEntry> GetAll(AuditFilter filter);
}
