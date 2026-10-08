using Domain.Entities;

namespace IDataAccess;

public interface IPlayerSkillRepository
{
    bool Exists(Guid playerId, Guid skillId);

    void Add(PlayerSkill playerSkill);

    IReadOnlyList<PlayerSkill> GetByPlayerId(Guid playerId);

    PlayerSkill? GetByPlayerAndSkill(Guid playerId, Guid skillId);

    void Remove(PlayerSkill playerSkill);
}
