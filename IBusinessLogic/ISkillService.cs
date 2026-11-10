using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface ISkillService
{
    (Skill? Skill, Notification Notification) CreateSkill(Guid actorId, CreateSkillRequest request);

    IReadOnlyList<Skill> GetSkills(GetSkillsQuery query);

    (Skill? Skill, Notification Notification) GetSkill(Guid id);

    (Skill? Skill, Notification Notification) UpdateSkill(Guid actorId, Guid id, UpdateSkillRequest request);
}
