using Domain.Entities;

namespace IDataAccess;

public interface ISkillRepository
{
    Task<bool> ExistsByCodeAsync(string code);

    Task AddAsync(Skill skill);
}
