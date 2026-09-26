using Domain.Entities;
using IDataAccess;

namespace DataAccess.Repositories;

public class SkillRepository(FarmeOrtDbContext context) : ISkillRepository
{
    public Task<bool> ExistsByCodeAsync(string code)
    {
        throw new NotImplementedException();
    }

    public async Task AddAsync(Skill skill)
    {
        context.Skills.Add(skill);
        await context.SaveChangesAsync();
    }
}
