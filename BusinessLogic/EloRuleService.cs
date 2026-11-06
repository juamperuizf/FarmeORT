using Domain.Entities;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class EloRuleService(IEloRuleRepository eloRuleRepository) : IEloRuleService
{
    public (EloRule? Rule, Notification Notification) CreateEloRule(CreateEloRuleRequest request)
    {
        _ = eloRuleRepository;
        return (null, new Notification());
    }

    public IReadOnlyList<EloRule> GetEloRules()
    {
        throw new NotImplementedException();
    }

    public (EloRule? Rule, Notification Notification) GetEloRule(Guid id)
    {
        throw new NotImplementedException();
    }

    public (EloRule? Rule, Notification Notification) UpdateEloRule(Guid id, UpdateEloRuleRequest request)
    {
        throw new NotImplementedException();
    }
}
