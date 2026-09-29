using Domain.Entities;

namespace IDataAccess;

public interface ISkillRepository
{
    Task<bool> ExistsByCodeAsync(string code);

    Task AddAsync(Skill skill);

    Task<IReadOnlyList<Skill>> GetAllAsync(SkillFilter filter);

    Task<Skill?> GetByIdAsync(Guid id);

    Task UpdateAsync(Skill skill);
}
