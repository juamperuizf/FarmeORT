using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IEloRuleService
{
    (EloRule? Rule, Notification Notification) CreateEloRule(CreateEloRuleRequest request);

    IReadOnlyList<EloRule> GetEloRules();

    (EloRule? Rule, Notification Notification) GetEloRule(Guid id);

    (EloRule? Rule, Notification Notification) UpdateEloRule(Guid id, UpdateEloRuleRequest request);
}
