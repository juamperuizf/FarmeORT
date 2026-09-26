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
        var skill = new Skill(request.Code, request.Name, request.Description, request.Category, request.Difficulty);

        await skillRepository.AddAsync(skill);

        return (skill, new Notification());
    }
}
