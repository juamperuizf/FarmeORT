using Domain.Entities;

namespace IDataAccess;

public interface IEnrollmentRepository
{
    Task AddAsync(Enrollment enrollment);

    Task<bool> ExistsAcceptedAsync(Guid playerId, Guid tournamentId);

    Task<int> CountAcceptedAsync(Guid tournamentId);

    Task<IReadOnlyList<User>> GetAcceptedPlayersWithoutSkillAsync(Guid tournamentId, Guid skillId);
}
