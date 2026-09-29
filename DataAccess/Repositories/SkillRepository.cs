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

    public async Task<IReadOnlyList<Skill>> GetAllAsync(SkillFilter filter)
    {
        var skills = context.Skills.AsQueryable();

        if(!string.IsNullOrWhiteSpace(filter.Name))
        {
            var name = filter.Name.ToUpperInvariant();
            skills = skills.Where(skill => skill.Name.ToUpper().Contains(name));
        }

        if(!string.IsNullOrWhiteSpace(filter.Category))
        {
            var category = filter.Category.ToUpperInvariant();
            skills = skills.Where(skill => skill.Category.ToUpper() == category);
        }

        if(filter.Difficulty is not null)
        {
            skills = skills.Where(skill => skill.Difficulty == filter.Difficulty);
        }

        if(filter.IsActive is not null)
        {
            skills = skills.Where(skill => skill.IsActive == filter.IsActive);
        }

        return await skills.OrderBy(skill => skill.Code).ToListAsync();
    }

    public async Task<Skill?> GetByIdAsync(Guid id)
    {
        return await context.Skills.SingleOrDefaultAsync(skill => skill.Id == id);
    }

    public async Task UpdateAsync(Skill skill)
    {
        context.Skills.Update(skill);
        await context.SaveChangesAsync();
    }
}
