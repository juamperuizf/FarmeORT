using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface ISkillService
{
    Task<(Skill? Skill, Notification Notification)> CreateSkill(CreateSkillRequest request);

    Task<IReadOnlyList<Skill>> GetSkills(GetSkillsQuery query);

    Task<(Skill? Skill, Notification Notification)> GetSkill(Guid id);

    Task<(Skill? Skill, Notification Notification)> UpdateSkill(Guid id, UpdateSkillRequest request);
}
