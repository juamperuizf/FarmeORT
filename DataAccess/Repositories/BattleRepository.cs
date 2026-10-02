using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class BattleRepository(FarmeOrtDbContext context) : IBattleRepository
{
    public Battle? GetById(Guid id)
    {
        return context.Battles
            .Include(battle => battle.PlayerA)
            .Include(battle => battle.PlayerB)
            .Include(battle => battle.CurrentPlayer)
            .Include(battle => battle.Round).ThenInclude(round => round.Tournament)
            .ThenInclude(tournament => tournament.RequiredSkills)
            .Include(battle => battle.Round).ThenInclude(round => round.Tournament)
            .ThenInclude(tournament => tournament.Organizer)
            .Include(battle => battle.Launches).ThenInclude(launch => launch.Player)
            .Include(battle => battle.Launches).ThenInclude(launch => launch.Skill)
            .FirstOrDefault(battle => battle.Id == id);
    }

    public IReadOnlyList<Battle> GetAll(BattleFilter filter)
    {
        throw new NotImplementedException();
    }

    public void AddLaunch(SkillLaunch launch)
    {
        context.SkillLaunches.Add(launch);
        context.SaveChanges();
    }

    public void SaveResolution()
    {
        context.SaveChanges();
    }
}
