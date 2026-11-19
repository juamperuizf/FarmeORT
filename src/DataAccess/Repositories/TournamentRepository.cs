using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class TournamentRepository(FarmeOrtDbContext context) : ITournamentRepository
{
    public bool ExistsByCode(string code)
    {
        return context.Tournaments.Any(tournament => tournament.Code == code);
    }

    public void Add(Tournament tournament)
    {
        context.Tournaments.Add(tournament);
        context.SaveChanges();
    }

    public IReadOnlyList<Tournament> GetAll(TournamentFilter filter)
    {
        var tournaments = context.Tournaments.Include(tournament => tournament.Organizer)
            .Include(tournament => tournament.Enrollments)
            .Where(tournament => filter.VisibleStatuses.Contains(tournament.Status));

        if(filter.Status is not null)
        {
            tournaments = tournaments.Where(tournament => tournament.Status == filter.Status);
        }

        if(filter.DateFrom is not null)
        {
            tournaments = tournaments.Where(tournament => tournament.StartDate >= filter.DateFrom);
        }

        if(filter.DateTo is not null)
        {
            tournaments = tournaments.Where(tournament => tournament.StartDate <= filter.DateTo);
        }

        if(!string.IsNullOrWhiteSpace(filter.Name))
        {
            var name = filter.Name.ToUpperInvariant();
            tournaments = tournaments.Where(tournament => tournament.Name.ToUpper().Contains(name));
        }

        if(filter.RequiredSkillId is not null)
        {
            tournaments = tournaments.Where(tournament =>
                tournament.RequiredSkills.Any(skill => skill.Id == filter.RequiredSkillId));
        }

        return tournaments.ToList();
    }

    public Tournament? GetById(Guid id)
    {
        return context.Tournaments.Include(tournament => tournament.Organizer)
            .Include(tournament => tournament.Champion)
            .Include(tournament => tournament.RequiredSkills)
            .Include(tournament => tournament.Enrollments).ThenInclude(enrollment => enrollment.Player)
            .Include(tournament => tournament.Rounds).ThenInclude(round => round.Battles).ThenInclude(battle => battle.PlayerA)
            .Include(tournament => tournament.Rounds).ThenInclude(round => round.Battles).ThenInclude(battle => battle.PlayerB)
            .Include(tournament => tournament.Rounds).ThenInclude(round => round.Battles).ThenInclude(battle => battle.StartingPlayer)
            .Include(tournament => tournament.Rounds).ThenInclude(round => round.Battles).ThenInclude(battle => battle.CurrentPlayer)
            .Include(tournament => tournament.Rounds).ThenInclude(round => round.Battles).ThenInclude(battle => battle.Winner)
            .SingleOrDefault(tournament => tournament.Id == id);
    }

    public IReadOnlyList<Tournament> GetByOrganizerId(Guid organizerId)
    {
        return context.Tournaments.AsNoTracking()
            .Where(tournament => tournament.Organizer.Id == organizerId)
            .ToList();
    }

    public void Update(Tournament tournament)
    {
        context.Tournaments.Update(tournament);
        context.SaveChanges();
    }

    public void AddRound(Round round)
    {
        context.Rounds.Add(round);
        context.SaveChanges();
    }
}
