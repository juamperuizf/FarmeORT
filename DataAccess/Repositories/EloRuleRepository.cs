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
        context.EloRules.Add(rule);
        context.SaveChanges();
    }

    public IReadOnlyList<EloRule> GetAll()
    {
        throw new NotImplementedException();
    }

    public EloRule? GetById(Guid id)
    {
        return context.EloRules.SingleOrDefault(rule => rule.Id == id);
    }

    public void Update(EloRule rule)
    {
        throw new NotImplementedException();
    }
}
