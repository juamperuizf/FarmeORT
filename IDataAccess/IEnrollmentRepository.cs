using Domain.Entities;

namespace IDataAccess;

public interface IEnrollmentRepository
{
    Task<IReadOnlyList<User>> GetAcceptedPlayersWithoutSkillAsync(Guid tournamentId, Guid skillId);
}
