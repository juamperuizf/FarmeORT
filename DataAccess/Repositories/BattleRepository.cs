using Domain.Entities;
using Domain.Enums;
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
        var battles = context.Battles.AsNoTracking()
            .Include(battle => battle.PlayerA)
            .Include(battle => battle.PlayerB)
            .Include(battle => battle.CurrentPlayer)
            .Include(battle => battle.Winner)
            .Include(battle => battle.Round)
            .Where(battle => battle.Round.Tournament.Id == filter.TournamentId);

        if(filter.Status is not null)
        {
            battles = battles.Where(battle => battle.Status == filter.Status);
        }

        if(filter.Round is not null)
        {
            battles = battles.Where(battle => battle.Round.Number == filter.Round);
        }

        if(filter.PlayerId is not null)
        {
            battles = battles.Where(battle => battle.PlayerA.Id == filter.PlayerId
                || battle.PlayerB.Id == filter.PlayerId);
        }

        return battles.OrderBy(battle => battle.Round.Number).ThenBy(battle => battle.Id).ToList();
    }

    public IReadOnlyList<Battle> GetByParticipant(Guid playerId, bool myTurn)
    {
        var battles = context.Battles.AsNoTracking()
            .Include(battle => battle.PlayerA)
            .Include(battle => battle.PlayerB)
            .Include(battle => battle.CurrentPlayer)
            .Include(battle => battle.Round).ThenInclude(round => round.Tournament)
            .Where(battle => battle.PlayerA.Id == playerId || battle.PlayerB.Id == playerId)
            .Where(battle => battle.Round.Tournament.Enrollments.Any(enrollment => enrollment.Player.Id == playerId
                && (enrollment.Status == EnrollmentStatus.Accepted || enrollment.Status == EnrollmentStatus.Eliminated)));

        if(myTurn)
        {
            battles = battles.Where(battle => battle.Status == BattleStatus.Pending
                && battle.CurrentPlayer != null && battle.CurrentPlayer.Id == playerId
                && battle.Round.Tournament.Status != TournamentStatus.Suspended);
        }

        return battles.OrderBy(battle => battle.Round.Tournament.Name)
            .ThenBy(battle => battle.Round.Number).ThenBy(battle => battle.Id).ToList();
    }

    public IReadOnlyList<Battle> GetUnresolvedByPlayerId(Guid playerId)
    {
        return context.Battles.AsNoTracking()
            .Include(battle => battle.Round).ThenInclude(round => round.Tournament)
            .Where(battle => (battle.PlayerA.Id == playerId || battle.PlayerB.Id == playerId)
                && (battle.Status == BattleStatus.Pending || battle.Status == BattleStatus.Arbitration))
            .ToList();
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
