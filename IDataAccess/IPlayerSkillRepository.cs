using Domain.Entities;

namespace IDataAccess;

public interface IPlayerSkillRepository
{
    Task<bool> ExistsAsync(Guid playerId, Guid skillId);

    Task AddAsync(PlayerSkill playerSkill);
}
