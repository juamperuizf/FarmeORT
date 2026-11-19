using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class PlayerSkillRepository(FarmeOrtDbContext context) : IPlayerSkillRepository
{
    public bool Exists(Guid playerId, Guid skillId)
    {
        return context.PlayerSkills.Any(declaration =>
            declaration.PlayerId == playerId && declaration.SkillId == skillId);
    }

    public void Add(PlayerSkill playerSkill)
    {
        context.PlayerSkills.Add(playerSkill);
        context.SaveChanges();
    }

    public IReadOnlyList<PlayerSkill> GetByPlayerId(Guid playerId)
    {
        return context.PlayerSkills
            .Include(declaration => declaration.Skill)
            .Where(declaration => declaration.PlayerId == playerId)
            .OrderBy(declaration => declaration.Skill.Code)
            .ToList();
    }

    public PlayerSkill? GetByPlayerAndSkill(Guid playerId, Guid skillId)
    {
        return context.PlayerSkills.SingleOrDefault(declaration =>
            declaration.PlayerId == playerId && declaration.SkillId == skillId);
    }

    public void Remove(PlayerSkill playerSkill)
    {
        context.PlayerSkills.Remove(playerSkill);
        context.SaveChanges();
    }
}
