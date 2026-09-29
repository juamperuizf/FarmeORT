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

    public Task<IReadOnlyList<Tournament>> GetAllAsync(TournamentFilter filter)
    {
        throw new NotImplementedException();
    }

    public Task<Tournament?> GetByIdAsync(Guid id)
    {
        throw new NotImplementedException();
    }
}
