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
            notification.AddError("Code is already registered.");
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

    public async Task<Skill?> GetSkill(Guid id)
    {
        return await skillRepository.GetByIdAsync(id);
    }

    public async Task<(Skill? Skill, Notification Notification)> UpdateSkill(Guid id, UpdateSkillRequest request)
    {
        var skill = await skillRepository.GetByIdAsync(id);

        if(skill is null)
        {
            return (null, new Notification());
        }

        var notification = skill.Update(request.Name, request.Description, request.Category, request.Difficulty);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        if(request.IsActive)
        {
            skill.Activate();
        }
        else
        {
            skill.Deactivate();
        }

        await skillRepository.UpdateAsync(skill);

        return (skill, notification);
    }
}
