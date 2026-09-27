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

    public Task<IReadOnlyList<Skill>> GetSkills(GetSkillsQuery query)
    {
        throw new NotImplementedException();
    }

    public Task<Skill?> GetSkill(Guid id)
    {
        throw new NotImplementedException();
    }
}
