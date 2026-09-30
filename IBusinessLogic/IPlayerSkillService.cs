using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IPlayerSkillService
{
    Task<(PlayerSkill? PlayerSkill, Notification Notification)> DeclareSkill(Guid playerId, PlayerSkillRequest request);

    Task<IReadOnlyList<PlayerSkill>> GetSkills(Guid playerId);
}
