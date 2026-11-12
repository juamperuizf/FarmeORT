using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IPlayerSkillService
{
    (PlayerSkill? PlayerSkill, Notification Notification) DeclareSkill(Guid playerId, PlayerSkillRequest request);

    IReadOnlyList<PlayerSkill> GetSkills(Guid playerId);

    Notification RemoveSkill(Guid playerId, Guid skillId);
}
