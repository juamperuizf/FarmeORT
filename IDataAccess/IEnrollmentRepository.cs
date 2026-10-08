using Domain.Entities;

namespace IDataAccess;

public interface IEnrollmentRepository
{
    void Add(Enrollment enrollment);

    Enrollment? GetById(Guid id);

    void Update(Enrollment enrollment);

    IReadOnlyList<Enrollment> GetAll(EnrollmentFilter filter);

    IReadOnlyList<Enrollment> GetByPlayerId(Guid playerId);

    bool ExistsAccepted(Guid playerId, Guid tournamentId);

    int CountAccepted(Guid tournamentId);

    IReadOnlyList<Enrollment> GetAcceptedByTournamentId(Guid tournamentId);

    IReadOnlyList<User> GetAcceptedPlayersWithoutSkill(Guid tournamentId, Guid skillId);
}
