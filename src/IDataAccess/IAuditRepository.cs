using Domain.Entities;

namespace IDataAccess;

public interface IAuditRepository
{
    void Stage(AuditEntry entry);

    IReadOnlyList<AuditEntry> GetAll(AuditFilter filter);
}
