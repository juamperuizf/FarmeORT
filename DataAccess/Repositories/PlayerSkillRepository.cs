using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class PlayerSkillRepository(FarmeOrtDbContext context) : IPlayerSkillRepository
{
    public async Task<bool> ExistsAsync(Guid playerId, Guid skillId)
    {
        return await context.PlayerSkills.AnyAsync(declaration =>
            declaration.PlayerId == playerId && declaration.SkillId == skillId);
    }

    public async Task AddAsync(PlayerSkill playerSkill)
    {
        context.PlayerSkills.Add(playerSkill);
        await context.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<PlayerSkill>> GetByPlayerIdAsync(Guid playerId)
    {
        return await context.PlayerSkills
            .Include(declaration => declaration.Skill)
            .Where(declaration => declaration.PlayerId == playerId)
            .OrderBy(declaration => declaration.Skill.Code)
            .ToListAsync();
    }
}
