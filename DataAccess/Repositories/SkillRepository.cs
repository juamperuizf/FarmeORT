using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class SkillRepository(FarmeOrtDbContext context) : ISkillRepository
{
    public async Task<bool> ExistsByCodeAsync(string code)
    {
        return await context.Skills.AnyAsync(skill => skill.Code == code);
    }

    public async Task AddAsync(Skill skill)
    {
        context.Skills.Add(skill);
        await context.SaveChangesAsync();
    }
}
