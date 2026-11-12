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
            notification.AddError("El nombre ya está registrado.", NotificationErrorKind.Conflict);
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
            notification.AddError("No se encontró la regla de ELO.", NotificationErrorKind.NotFound);
        }

        return (rule, notification);
    }

    public (EloRule? Rule, Notification Notification) UpdateEloRule(Guid id, UpdateEloRuleRequest request)
    {
        var rule = eloRuleRepository.GetById(id);

        if(rule is null)
        {
            var missingNotification = new Notification();
            missingNotification.AddError("No se encontró la regla de ELO.", NotificationErrorKind.NotFound);
            return (null, missingNotification);
        }

        var candidateName = request.Name?.Trim() ?? string.Empty;
        if(candidateName.Length > 0 && eloRuleRepository.ExistsByNameExcluding(candidateName, id))
        {
            var conflictNotification = new Notification();
            conflictNotification.AddError("El nombre ya está registrado.", NotificationErrorKind.Conflict);
            return (null, conflictNotification);
        }

        var notification = rule.Update(request.Name!, request.KFactor);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        eloRuleRepository.Update(rule);

        return (rule, notification);
    }
}
