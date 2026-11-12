using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class SkillService(ISkillRepository skillRepository, IAuditTrail auditTrail) : ISkillService
{
    public (Skill? Skill, Notification Notification) CreateSkill(Guid actorId, CreateSkillRequest request)
    {
        return Create(actorId, request, "Skill created.");
    }

    public (Skill? Skill, Notification Notification) CreateImportedSkill(Guid actorId, CreateSkillRequest request,
        string importerName)
    {
        return Create(actorId, request, $"Skill created by importer '{importerName}'.");
    }

    private (Skill? Skill, Notification Notification) Create(Guid actorId, CreateSkillRequest request,
        string description)
    {
        var (skill, notification) = Skill.Create(request.Code, request.Name, request.Description,
            request.Category, request.Difficulty);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        if(skillRepository.ExistsByCode(skill!.Code))
        {
            notification.AddError("El código ya está registrado.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        auditTrail.Record(AuditedEntity.Skill, skill.Id, description, actorId);
        skillRepository.Add(skill);

        return (skill, notification);
    }

    public IReadOnlyList<Skill> GetSkills(GetSkillsQuery query)
    {
        var filter = new SkillFilter(query.Name, query.Category, query.Difficulty, query.IsActive);

        return skillRepository.GetAll(filter);
    }

    public (Skill? Skill, Notification Notification) GetSkill(Guid id)
    {
        var skill = skillRepository.GetById(id);
        var notification = new Notification();
        if(skill is null)
        {
            notification.AddError("No se encontró la skill.", NotificationErrorKind.NotFound);
        }

        return (skill, notification);
    }

    public (Skill? Skill, Notification Notification) UpdateSkill(Guid actorId, Guid id, UpdateSkillRequest request)
    {
        var skill = skillRepository.GetById(id);

        if(skill is null)
        {
            var missingNotification = new Notification();
            missingNotification.AddError("No se encontró la skill.", NotificationErrorKind.NotFound);
            return (null, missingNotification);
        }

        var wasActive = skill.IsActive;
        var notification = skill.Update(request.Name, request.Description, request.Category, request.Difficulty,
            request.IsActive);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        auditTrail.Record(AuditedEntity.Skill, skill.Id, UpdateDescription(wasActive, skill.IsActive), actorId);
        skillRepository.Update(skill);

        return (skill, notification);
    }

    private static string UpdateDescription(bool wasActive, bool isActive)
    {
        if(wasActive == isActive)
        {
            return "Skill updated.";
        }

        return isActive ? "Skill updated and activated." : "Skill updated and deactivated.";
    }
}
