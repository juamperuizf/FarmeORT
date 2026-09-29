using Domain.Entities;

namespace IDataAccess;

public interface IPlayerSkillRepository
{
    Task AddAsync(PlayerSkill playerSkill);
}
