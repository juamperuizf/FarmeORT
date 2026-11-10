using Domain.Entities;
using IDataAccess;

namespace DataAccess.Repositories;

public class AuditRepository(FarmeOrtDbContext context) : IAuditRepository
{
    public IReadOnlyList<AuditEntry> GetAll(AuditFilter filter)
    {
        _ = context;
        return [];
    }
}
