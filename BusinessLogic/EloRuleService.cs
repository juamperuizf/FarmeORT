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
        var (rule, notification) = EloRule.Create(request.Name, request.KFactor);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        if(eloRuleRepository.ExistsByName(rule!.Name))
        {
            notification.AddError("Name is already registered.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        eloRuleRepository.Add(rule);

        return (rule, notification);
    }

    public IReadOnlyList<EloRule> GetEloRules()
    {
        return eloRuleRepository.GetAll();
    }

    public (EloRule? Rule, Notification Notification) GetEloRule(Guid id)
    {
        var rule = eloRuleRepository.GetById(id);
        var notification = new Notification();
        if(rule is null)
        {
            notification.AddError("Elo rule was not found.", NotificationErrorKind.NotFound);
        }

        return (rule, notification);
    }

    public (EloRule? Rule, Notification Notification) UpdateEloRule(Guid id, UpdateEloRuleRequest request)
    {
        throw new NotImplementedException();
    }
}
