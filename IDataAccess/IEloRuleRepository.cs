using Domain.Entities;

namespace IDataAccess;

public interface IEloRuleRepository
{
    bool ExistsByName(string name);

    bool ExistsByNameExcluding(string name, Guid excludedId);

    void Add(EloRule rule);

    IReadOnlyList<EloRule> GetAll();

    EloRule? GetById(Guid id);

    void Update(EloRule rule);
}
