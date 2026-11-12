using Domain.Entities;
using IDataAccess;

namespace DataAccess.Repositories;

public class EloRuleRepository(FarmeOrtDbContext context) : IEloRuleRepository
{
    public bool ExistsByName(string name)
    {
        var normalizedName = name.ToUpperInvariant();
        return context.EloRules.Any(rule => rule.Name.ToUpper() == normalizedName);
    }

    public bool ExistsByNameExcluding(string name, Guid excludedId)
    {
        var normalizedName = name.ToUpperInvariant();
        return context.EloRules.Any(rule => rule.Id != excludedId && rule.Name.ToUpper() == normalizedName);
    }

    public void Add(EloRule rule)
    {
        context.EloRules.Add(rule);
        context.SaveChanges();
    }

    public IReadOnlyList<EloRule> GetAll()
    {
        return context.EloRules.OrderBy(rule => rule.Name).ToList();
    }

    public EloRule? GetById(Guid id)
    {
        return context.EloRules.SingleOrDefault(rule => rule.Id == id);
    }

    public void Update(EloRule rule)
    {
        context.EloRules.Update(rule);
        context.SaveChanges();
    }
}
