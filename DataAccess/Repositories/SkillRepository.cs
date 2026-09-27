using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class SkillRepository(FarmeOrtDbContext context) : ISkillRepository
{
    public async Task<bool> ExistsByCodeAsync(string code)
    {
        var normalizedCode = code.ToUpperInvariant();
        return await context.Skills.AnyAsync(skill => skill.Code.ToUpper() == normalizedCode);
    }

    public async Task AddAsync(Skill skill)
    {
        context.Skills.Add(skill);
        await context.SaveChangesAsync();
    }

    public Task<IReadOnlyList<Skill>> GetAllAsync(SkillFilter filter)
    {
        throw new NotImplementedException();
    }

    public Task<Skill?> GetByIdAsync(Guid id)
    {
        throw new NotImplementedException();
    }
}
