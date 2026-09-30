using Domain.Entities;

namespace IDataAccess;

public interface ITournamentRepository
{
    Task<bool> ExistsByCodeAsync(string code);

    Task AddAsync(Tournament tournament);

    Task<IReadOnlyList<Tournament>> GetAllAsync(TournamentFilter filter);

    Task<Tournament?> GetByIdAsync(Guid id);

    Task UpdateAsync(Tournament tournament);
}
