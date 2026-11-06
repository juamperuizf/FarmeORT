using Domain.Entities;
using IDataAccess;

namespace DataAccess.Repositories;

public class EloRuleRepository(FarmeOrtDbContext context) : IEloRuleRepository
{
    public bool ExistsByName(string name)
    {
        throw new NotImplementedException();
    }

    public bool ExistsByNameExcluding(string name, Guid excludedId)
    {
        throw new NotImplementedException();
    }

    public void Add(EloRule rule)
    {
        _ = context;
        throw new NotImplementedException();
    }

    public IReadOnlyList<EloRule> GetAll()
    {
        throw new NotImplementedException();
    }

    public EloRule? GetById(Guid id)
    {
        throw new NotImplementedException();
    }

    public void Update(EloRule rule)
    {
        throw new NotImplementedException();
    }
}
