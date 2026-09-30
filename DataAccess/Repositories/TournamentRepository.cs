using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class TournamentRepository(FarmeOrtDbContext context) : ITournamentRepository
{
    public async Task<bool> ExistsByCodeAsync(string code)
    {
        return await context.Tournaments.AnyAsync(tournament => tournament.Code == code);
    }

    public async Task AddAsync(Tournament tournament)
    {
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Tournament>> GetAllAsync(TournamentFilter filter)
    {
        var tournaments = context.Tournaments.Include(tournament => tournament.Organizer)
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

        return await tournaments.ToListAsync();
    }

    public async Task<Tournament?> GetByIdAsync(Guid id)
    {
        return await context.Tournaments.Include(tournament => tournament.Organizer)
            .Include(tournament => tournament.RequiredSkills)
            .SingleOrDefaultAsync(tournament => tournament.Id == id);
    }

    public async Task UpdateAsync(Tournament tournament)
    {
        context.Tournaments.Update(tournament);
        await context.SaveChangesAsync();
    }
}
