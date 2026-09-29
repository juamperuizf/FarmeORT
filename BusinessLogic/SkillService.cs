using Domain.Entities;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class SkillService(ISkillRepository skillRepository) : ISkillService
{
    public async Task<(Skill? Skill, Notification Notification)> CreateSkill(CreateSkillRequest request)
    {
        var (skill, notification) = Skill.Create(request.Code, request.Name, request.Description,
            request.Category, request.Difficulty);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        if(await skillRepository.ExistsByCodeAsync(skill!.Code))
        {
            notification.AddError("Code is already registered.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        await skillRepository.AddAsync(skill);

        return (skill, notification);
    }

    public async Task<IReadOnlyList<Skill>> GetSkills(GetSkillsQuery query)
    {
        var filter = new SkillFilter(query.Name, query.Category, query.Difficulty, query.IsActive);

        return await skillRepository.GetAllAsync(filter);
    }

    public async Task<(Skill? Skill, Notification Notification)> GetSkill(Guid id)
    {
        var skill = await skillRepository.GetByIdAsync(id);
        var notification = new Notification();
        if(skill is null)
        {
            notification.AddError("Skill was not found.", NotificationErrorKind.NotFound);
        }

        return (skill, notification);
    }

    public async Task<(Skill? Skill, Notification Notification)> UpdateSkill(Guid id, UpdateSkillRequest request)
    {
        var skill = await skillRepository.GetByIdAsync(id);

        if(skill is null)
        {
            var missingNotification = new Notification();
            missingNotification.AddError("Skill was not found.", NotificationErrorKind.NotFound);
            return (null, missingNotification);
        }

        var notification = skill.Update(request.Name, request.Description, request.Category, request.Difficulty,
            request.IsActive);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        await skillRepository.UpdateAsync(skill);

        return (skill, notification);
    }
}
