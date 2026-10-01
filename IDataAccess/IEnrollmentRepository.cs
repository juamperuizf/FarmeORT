using Domain.Entities;

namespace IDataAccess;

public interface IEnrollmentRepository
{
    Task AddAsync(Enrollment enrollment);

    Task<Enrollment?> GetByIdAsync(Guid id);

    Task UpdateAsync(Enrollment enrollment);

    Task<IReadOnlyList<Enrollment>> GetAllAsync(EnrollmentFilter filter);

    Task<bool> ExistsAcceptedAsync(Guid playerId, Guid tournamentId);

    Task<int> CountAcceptedAsync(Guid tournamentId);

    Task<IReadOnlyList<User>> GetAcceptedPlayersWithoutSkillAsync(Guid tournamentId, Guid skillId);
}
