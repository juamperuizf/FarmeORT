using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class AuditRepository(FarmeOrtDbContext context) : IAuditRepository
{
    public void Stage(AuditEntry entry)
    {
        context.AuditEntries.Add(entry);
    }

    public IReadOnlyList<AuditEntry> GetAll(AuditFilter filter)
    {
        return context.AuditEntries.AsNoTracking()
            .Where(entry => entry.Entity == filter.Entity && entry.EntityId == filter.EntityId
                && entry.OccurredAt >= filter.From && entry.OccurredAt <= filter.To)
            .OrderBy(entry => entry.OccurredAt)
            .ToList();
    }
}
